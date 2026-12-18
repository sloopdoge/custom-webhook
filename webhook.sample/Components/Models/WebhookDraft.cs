using System.ComponentModel.DataAnnotations;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Models;

public sealed class WebhookDraft
{
    [Required(ErrorMessage = "Вкажіть назву вебхука.")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть шлях вебхука.")]
    public string Path { get; set; } = "/webhooks/";

    public string HttpMethod { get; set; } = "POST";
    public bool IsEnabled { get; set; } = true;

    [Required(ErrorMessage = "Вкажіть JSON-схему запиту.")]
    public string RequestSchemaJson { get; set; } = "{}";

    [Required(ErrorMessage = "Вкажіть JSON-схему відповіді.")]
    public string ResponseSchemaJson { get; set; } = "{}";

    [Required(ErrorMessage = "Вкажіть JSON-тіло відповіді.")]
    public string ResponseBodyJson { get; set; } = "{\n  \"ok\": true\n}";

    [Range(200, 599, ErrorMessage = "Статус-код має бути від 200 до 599.")]
    public int ResponseStatusCode { get; set; } = 200;

    public List<RuleDraft> Rules { get; set; } = [];

    public WebhookAuthenticationType AuthenticationType { get; set; } = WebhookAuthenticationType.None;
    public string? BearerToken { get; set; }

    public List<ResponseParameterBinding> ResponseBindings { get; set; } = [];

    public WebhookConfiguration ToConfiguration()
    {
        var fields = RequestSchemaField.FromSchema(RequestSchemaJson);
        foreach (var rule in Rules)
            if (!fields.Any(field => field.Name == rule.Field))
                throw new ArgumentException(
                    $"Поле '{rule.Field}' у правилі відсутнє у схемі запиту. Виберіть наявне поле або приберіть правило.");

        return new(Name, Path, HttpMethod, IsEnabled,
            RequestSchemaJson, ResponseSchemaJson, ResponseBodyJson, ResponseStatusCode,
            Rules.Select(x => x.ToRule()).ToArray(), AuthenticationType, BearerToken, ResponseBindings.ToArray());
    }

    public static WebhookDraft From(WebhookConfiguration c) => new()
    {
        Name = c.Name, Path = c.Path, HttpMethod = c.HttpMethod, IsEnabled = c.IsEnabled,
        RequestSchemaJson = c.RequestSchemaJson, ResponseSchemaJson = c.ResponseSchemaJson,
        ResponseBodyJson = c.ResponseBodyJson, ResponseStatusCode = c.ResponseStatusCode,
        Rules = (c.RequestFieldRules ?? []).Select(RuleDraft.From).ToList(),
        AuthenticationType = c.AuthenticationType, BearerToken = c.BearerToken,
        ResponseBindings = (c.ResponseBindings ?? []).ToList()
    };
}