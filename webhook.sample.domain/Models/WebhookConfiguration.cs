using System.Text.Json;

namespace webhook.sample.domain.Models;

public record WebhookConfiguration(
    string Name,
    string Path,
    string HttpMethod,
    bool IsEnabled,
    string RequestSchemaJson,
    string ResponseSchemaJson,
    string ResponseBodyJson,
    int ResponseStatusCode = 200,
    IReadOnlyList<RequestFieldRule>? RequestFieldRules = null);

public record RequestFieldRule(string Field, JsonElement ExpectedValue, bool IgnoreCase = false);

public record WebhookConfigurationView(Guid Id, WebhookConfiguration Configuration);