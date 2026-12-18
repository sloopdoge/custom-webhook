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
    IReadOnlyList<RequestFieldRule>? RequestFieldRules = null,
    WebhookAuthenticationType AuthenticationType = WebhookAuthenticationType.None,
    string? BearerToken = null,
    IReadOnlyList<ResponseParameterBinding>? ResponseBindings = null);

// Puts a request parameter value into the response body value at a JSON Pointer path.
public record ResponseParameterBinding(string Path, string Parameter);

public enum WebhookAuthenticationType
{
    None,
    Bearer
}

public record RequestFieldRule(string Field, JsonElement ExpectedValue, bool IgnoreCase = false);

public record WebhookConfigurationView(Guid Id, WebhookConfiguration Configuration);