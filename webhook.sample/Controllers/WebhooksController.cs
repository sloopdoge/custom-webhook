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
        var headers = WebhookRequestLogStore.Limit(string.Join("\n", Request.Headers.Select(header =>
            $"{header.Key}: {(IsSensitiveHeader(header.Key) ? "[приховано]" : WebhookRequestLogStore.Limit(header.Value.ToString()))}")));
        try
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true, leaveOpen: true);
            rawBody = await reader.ReadToEndAsync(cancellationToken);
            var result = await HandleCore(path, rawBody, cancellationToken);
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
                stopwatch.Elapsed.TotalMilliseconds));
        }
    }

    private static bool IsSensitiveHeader(string name) =>
        name.Equals("Authorization", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Cookie", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("X-Api-Key", StringComparison.OrdinalIgnoreCase);

    private async Task<IActionResult> HandleCore(string? path, string rawBody, CancellationToken cancellationToken)
    {
        logger.LogInformation("Received webhook {Method} {Path}", Request.Method, Request.Path);

        // GET and requests without a body are evaluated as JSON null.
        JsonElement body;
        try
        {
            if (Request.ContentLength == 0 ||
                (Request.ContentLength is null && !Request.Headers.ContainsKey("Transfer-Encoding")))
            {
                body = JsonSerializer.SerializeToElement<object?>(null);
            }
            else
            {
                if (!Request.HasJsonContentType())
                    return StatusCode(415, new { error = "Content-Type must be application/json." });
                using var document = JsonDocument.Parse(rawBody);
                body = document.RootElement.Clone();
            }
        }
        catch (JsonException)
        {
            return BadRequest(new { error = "Invalid JSON body." });
        }

        var result = await executionService.ExecuteAsync("/" + path, Request.Method, body, cancellationToken);
        if (result.Error is not null) return StatusCode(result.StatusCode, new { error = result.Error });

        return new ContentResult
        {
            Content = result.ResponseJson,
            ContentType = "application/json",
            StatusCode = result.StatusCode
        };
    }
}