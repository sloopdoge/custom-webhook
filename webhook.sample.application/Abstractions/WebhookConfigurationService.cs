using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using webhook.sample.application.Interfaces;
using webhook.sample.domain.Models;
using webhook.sample.repository;

namespace webhook.sample.application.Abstractions;

public class WebhookConfigurationService(WebhookDbContext database, WebhookSchemaValidator validator)
    : IWebhookConfigurationService
{
    private static readonly HashSet<string> SupportedMethods = ["GET", "POST", "PUT", "PATCH", "DELETE"];

    public async Task<IReadOnlyList<WebhookConfigurationView>> ListAsync(CancellationToken cancellationToken = default)
    {
        var items = await database.Webhooks.AsNoTracking().OrderBy(x => x.Path).ToListAsync(cancellationToken);
        return items.Select(ToView).ToArray();
    }

    public async Task<WebhookConfigurationView?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var item = await database.Webhooks.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        return item is null ? null : ToView(item);
    }

    public async Task<WebhookConfigurationView> CreateAsync(WebhookConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var item = new WebhookDefinition { Id = Guid.NewGuid() };
        await ApplyAsync(item, configuration, cancellationToken);
        database.Webhooks.Add(item);
        await database.SaveChangesAsync(cancellationToken);
        return ToView(item);
    }

    public async Task<WebhookConfigurationView?> UpdateAsync(Guid id, WebhookConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        var item = await database.Webhooks.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (item is null) return null;
        await ApplyAsync(item, configuration, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        return ToView(item);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await database.Webhooks.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    private async Task ApplyAsync(WebhookDefinition item, WebhookConfiguration config,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.Name);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.Path);
        ArgumentException.ThrowIfNullOrWhiteSpace(config.HttpMethod);
        var path = WebhookPathTemplate.Parse(config.Path);
        var method = config.HttpMethod.Trim().ToUpperInvariant();
        if (!SupportedMethods.Contains(method)) throw new ArgumentException("Unsupported HTTP method.");
        // Every configured response includes a JSON body.
        if (config.ResponseStatusCode is < 200 or > 599 or 204 or 205 or 304)
            throw new ArgumentException("Status code must allow a JSON response body.");
        validator.ValidateConfiguration(config.RequestSchemaJson, config.ResponseSchemaJson, config.ResponseBodyJson);
        // Templates such as /a/{x} and /a/{y} match the same requests, so compare route shapes.
        var siblingPaths = await database.Webhooks.Where(x => x.Id != item.Id && x.HttpMethod == method)
            .Select(x => x.Path).ToListAsync(cancellationToken);
        if (siblingPaths.Any(x =>
                WebhookPathTemplate.TryParse(x, out var other) && other.RouteShape == path.RouteShape))
            throw new InvalidOperationException("A webhook already exists for this path and method.");

        if (!Enum.IsDefined(config.AuthenticationType))
            throw new ArgumentException("Unsupported authentication type.");
        var bearerToken = config.AuthenticationType == WebhookAuthenticationType.Bearer
            ? config.BearerToken?.Trim()
            : null;
        if (config.AuthenticationType == WebhookAuthenticationType.Bearer &&
            (string.IsNullOrEmpty(bearerToken) || bearerToken.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))))
            throw new ArgumentException("Вкажіть Bearer-токен без пробілів.");

        var rules = config.RequestFieldRules ?? [];
        foreach (var rule in rules)
        {
            if (rule is null || string.IsNullOrWhiteSpace(rule.Field))
                throw new ArgumentException("Вкажіть назву поля для кожного правила.");
            if (rule.ExpectedValue.ValueKind == JsonValueKind.Undefined)
                throw new ArgumentException($"Вкажіть очікуване значення поля '{rule.Field}'.");
            if (rule.IgnoreCase && rule.ExpectedValue.ValueKind != JsonValueKind.String)
                throw new ArgumentException($"Ігнорування регістру доступне лише для текстового поля '{rule.Field}'.");
        }

        if (rules.Select(x => x.Field).Distinct(StringComparer.Ordinal).Count() != rules.Count)
            throw new ArgumentException("Для одного поля можна задати лише одне правило рівності.");

        var bindings = config.ResponseBindings ?? [];
        WebhookResponseTemplate.Validate(config.ResponseBodyJson, bindings, path.Parameters.Select(x => x.Name));

        item.RequestFieldRulesJson = JsonSerializer.Serialize(rules);
        item.ResponseBindingsJson = JsonSerializer.Serialize(bindings);
        item.Name = config.Name.Trim();
        item.Path = path.Normalized;
        item.AuthenticationType = config.AuthenticationType;
        item.BearerToken = bearerToken;
        item.HttpMethod = method;
        item.IsEnabled = config.IsEnabled;
        item.RequestSchemaJson = config.RequestSchemaJson;
        item.ResponseSchemaJson = config.ResponseSchemaJson;
        item.ResponseBodyJson = config.ResponseBodyJson;
        item.ResponseStatusCode = config.ResponseStatusCode;
    }

    private static WebhookConfigurationView ToView(WebhookDefinition x) => new(x.Id,
        (WebhookConfiguration)new(x.Name, x.Path, x.HttpMethod, x.IsEnabled, x.RequestSchemaJson,
            x.ResponseSchemaJson, x.ResponseBodyJson, x.ResponseStatusCode,
            JsonSerializer.Deserialize<RequestFieldRule[]>(x.RequestFieldRulesJson) ?? [],
            x.AuthenticationType, x.BearerToken,
            JsonSerializer.Deserialize<ResponseParameterBinding[]>(x.ResponseBindingsJson) ?? []));
}