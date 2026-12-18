using System.Text.Json;

namespace webhook.sample.application.Interfaces;

public record WebhookExecutionResult(int StatusCode, string? ResponseJson, string? Error = null)
{
    // Set when the request was routed to a configured webhook, even if it was rejected.
    public Guid? WebhookId { get; init; }
    public IReadOnlyDictionary<string, string>? Parameters { get; init; }
    public bool BearerChallenge { get; init; }
}

// BodyError is returned only after routing and authentication succeed, so callers cannot
// learn anything about a protected webhook by sending an invalid body.
public record WebhookRequest(
    string Path,
    string Method,
    IReadOnlyDictionary<string, string> Query,
    string? Authorization,
    JsonElement Body,
    WebhookExecutionResult? BodyError = null);

public interface IWebhookExecutionService
{
    Task<WebhookExecutionResult> ExecuteAsync(WebhookRequest request, CancellationToken cancellationToken = default);
}