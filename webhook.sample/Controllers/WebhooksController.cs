using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using webhook.sample.application.Abstractions;
using webhook.sample.application.Interfaces;

namespace webhook.sample.Controllers;

[ApiController]
[Route("{**path}")]
public class WebhooksController(
    IWebhookExecutionService executionService,
    WebhookRequestLogStore requestLogs,
    ILogger<WebhooksController> logger) : ControllerBase
{
    [AcceptVerbs("GET", "POST", "PUT", "PATCH", "DELETE")]
    public async Task<IActionResult> Handle(string? path, CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        var rawBody = "";
        var statusCode = 500;
        var responseBody = JsonSerializer.Serialize(new { error = "Internal server error." });
        WebhookExecutionResult? execution = null;
        var headers = WebhookRequestLogStore.Limit(string.Join("\n", Request.Headers.Select(header =>
            $"{header.Key}: {(IsSensitiveHeader(header.Key) ? "[приховано]" : WebhookRequestLogStore.Limit(header.Value.ToString()))}")));
        try
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            rawBody = await reader.ReadToEndAsync(cancellationToken);
            (var result, execution) = await HandleCore(path, rawBody, cancellationToken);
            statusCode = result switch
            {
                ObjectResult value => value.StatusCode ?? 200,
                ContentResult value => value.StatusCode ?? 200,
                _ => 200
            };
            responseBody = result switch
            {
                ObjectResult value => JsonSerializer.Serialize(value.Value),
                ContentResult value => value.Content ?? "",
                _ => ""
            };
            return result;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            statusCode = 499;
            responseBody = "Запит скасовано клієнтом.";
            throw;
        }
        finally
        {
            requestLogs.Add(new(Guid.NewGuid(), timestamp, Request.Method, Request.Path.Value ?? "/",
                Request.QueryString.Value ?? "", headers, rawBody, statusCode, responseBody,
                stopwatch.Elapsed.TotalMilliseconds, execution?.WebhookId, execution?.Parameters));
        }
    }

    private static bool IsSensitiveHeader(string name) =>
        name.Equals("Authorization", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Cookie", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("X-Api-Key", StringComparison.OrdinalIgnoreCase);

    private async Task<(IActionResult Result, WebhookExecutionResult Execution)> HandleCore(string? path,
        string rawBody, CancellationToken cancellationToken)
    {
        logger.LogInformation("Received webhook {Method} {Path}", Request.Method, Request.Path);

        // GET and requests without a body are evaluated as JSON null.
        var body = JsonSerializer.SerializeToElement<object?>(null);
        WebhookExecutionResult? bodyError = null;
        if (Request.ContentLength != 0 &&
            (Request.ContentLength is not null || Request.Headers.ContainsKey("Transfer-Encoding")))
        {
            if (!Request.HasJsonContentType())
                bodyError = new(415, null, "Content-Type must be application/json.");
            else
                try
                {
                    using var document = JsonDocument.Parse(rawBody);
                    body = document.RootElement.Clone();
                }
                catch (JsonException)
                {
                    bodyError = new(400, null, "Invalid JSON body.");
                }
        }

        var query = Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        var request = new WebhookRequest("/" + path, Request.Method, query, Request.Headers.Authorization.ToString(),
            body, bodyError);
        var execution = await executionService.ExecuteAsync(request, cancellationToken);
        if (execution.BearerChallenge) Response.Headers.WWWAuthenticate = "Bearer";
        if (execution.Error is not null)
            return (StatusCode(execution.StatusCode, new { error = execution.Error }), execution);

        return (new ContentResult
        {
            Content = execution.ResponseJson,
            ContentType = "application/json",
            StatusCode = execution.StatusCode
        }, execution);
    }
}