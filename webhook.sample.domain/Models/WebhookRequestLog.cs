namespace webhook.sample.domain.Models;

public sealed record WebhookRequestLog(
    Guid Id,
    DateTimeOffset Timestamp,
    string Method,
    string Path,
    string QueryString,
    string RequestHeaders,
    string RequestBody,
    int StatusCode,
    string ResponseBody,
    double DurationMilliseconds);