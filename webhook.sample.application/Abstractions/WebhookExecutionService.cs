using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using webhook.sample.application.Interfaces;
using webhook.sample.domain.Models;
using webhook.sample.repository;

namespace webhook.sample.application.Abstractions;

public class WebhookExecutionService(
    WebhookDbContext database,
    WebhookSchemaValidator validator,
    ILogger<WebhookExecutionService> logger) : IWebhookExecutionService
{
    public async Task<WebhookExecutionResult> ExecuteAsync(WebhookRequest request,
        CancellationToken cancellationToken = default)
    {
        var method = request.Method.ToUpperInvariant();
        var candidates = await database.Webhooks.AsNoTracking().Where(x => x.HttpMethod == method)
            .ToListAsync(cancellationToken);

        // Enabled webhooks win; among them a literal segment beats a parameter.
        var match = candidates.Select(x => TryMatch(x, request)).OfType<RouteMatch>()
            .OrderByDescending(x => x.Webhook.IsEnabled)
            .ThenByDescending(x => x.Specificity, StringComparer.Ordinal)
            .FirstOrDefault();
        if (match is null) return new(404, null, "Webhook not found.");

        var config = match.Webhook;

        WebhookExecutionResult Result(int statusCode, string? json, string? error = null) =>
            new(statusCode, json, error) { WebhookId = config.Id, Parameters = match.Values };

        if (!config.IsEnabled) return Result(404, null, "Webhook not found.");

        if (config.AuthenticationType == WebhookAuthenticationType.Bearer &&
            !IsBearerAuthorized(request.Authorization, config.BearerToken))
        {
            logger.LogWarning("Request rejected by bearer authentication for webhook {WebhookId}", config.Id);
            return Result(401, null, "Unauthorized.") with { BearerChallenge = true };
        }

        if (request.BodyError is { } bodyError) return Result(bodyError.StatusCode, null, bodyError.Error);
        var body = request.Body;

        if (!validator.IsValid(validator.Parse(config.RequestSchemaJson), body))
        {
            logger.LogWarning("Request rejected by schema for webhook {WebhookId}", config.Id);
            return Result(400, null, "Request body does not match request schema.");
        }

        var rules = JsonSerializer.Deserialize<RequestFieldRule[]>(config.RequestFieldRulesJson) ?? [];
        foreach (var rule in rules)
        {
            if (body.ValueKind != JsonValueKind.Object || !body.TryGetProperty(rule.Field, out var actual))
                return Result(400, null, $"Required field '{rule.Field}' is missing.");

            var matches = rule.IgnoreCase && actual.ValueKind == JsonValueKind.String &&
                          rule.ExpectedValue.ValueKind == JsonValueKind.String
                ? string.Equals(actual.GetString(), rule.ExpectedValue.GetString(), StringComparison.OrdinalIgnoreCase)
                : JsonElement.DeepEquals(actual, rule.ExpectedValue);
            if (!matches)
            {
                logger.LogWarning("Request rejected by field rule for webhook {WebhookId}", config.Id);
                return Result(400, null, $"Field '{rule.Field}' does not match its configured value.");
            }
        }

        var bindings = JsonSerializer.Deserialize<ResponseParameterBinding[]>(config.ResponseBindingsJson) ?? [];
        var responseJson = WebhookResponseTemplate.Apply(config.ResponseBodyJson, bindings, match.Values);

        // Validate after substitution: a parameter value may break a schema constraint such as maxLength.
        using var response = JsonDocument.Parse(responseJson);
        if (!validator.IsValid(validator.Parse(config.ResponseSchemaJson), response.RootElement))
        {
            logger.LogError("Response for webhook {WebhookId} does not match its schema", config.Id);
            return Result(500, null, "Webhook response does not match response schema.");
        }

        logger.LogInformation("Webhook {WebhookId} handled with status {StatusCode}", config.Id,
            config.ResponseStatusCode);
        return Result(config.ResponseStatusCode, responseJson);
    }

    private static RouteMatch? TryMatch(WebhookDefinition webhook, WebhookRequest request) =>
        WebhookPathTemplate.TryParse(webhook.Path, out var template) &&
        template.Match(request.Path, request.Query) is { } values
            ? new(webhook, template.Specificity, values)
            : null;

    private sealed record RouteMatch(
        WebhookDefinition Webhook,
        string Specificity,
        IReadOnlyDictionary<string, string> Values);

    private static bool IsBearerAuthorized(string? authorization, string? expectedToken)
    {
        const string scheme = "Bearer ";
        if (string.IsNullOrEmpty(expectedToken) || authorization is null ||
            !authorization.StartsWith(scheme, StringComparison.OrdinalIgnoreCase))
            return false;

        // Hashing first makes the comparison constant-time regardless of token length.
        var actual = SHA256.HashData(Encoding.UTF8.GetBytes(authorization[scheme.Length..].Trim()));
        var expected = SHA256.HashData(Encoding.UTF8.GetBytes(expectedToken));
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}