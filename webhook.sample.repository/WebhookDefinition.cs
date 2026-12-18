using webhook.sample.domain.Models;

namespace webhook.sample.repository;

public class WebhookDefinition
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string HttpMethod { get; set; } = "POST";
    public bool IsEnabled { get; set; } = true;
    public string RequestSchemaJson { get; set; } = "{}";
    public string RequestFieldRulesJson { get; set; } = "[]";
    public string ResponseSchemaJson { get; set; } = "{}";
    public string ResponseBodyJson { get; set; } = "{}";
    public string ResponseBindingsJson { get; set; } = "[]";
    public int ResponseStatusCode { get; set; } = 200;
    public WebhookAuthenticationType AuthenticationType { get; set; } = WebhookAuthenticationType.None;

    // Stored as plain text so it can be shown and copied in the configuration UI.
    public string? BearerToken { get; set; }
}