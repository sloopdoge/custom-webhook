using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Components;

namespace webhook.sample.Components.Logs;

public partial class LogBody
{
    [Parameter] public string Title { get; set; } = "";
    [Parameter] public string? Body { get; set; }

    private static readonly JsonSerializerOptions DisplayJsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static string FormatJson(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            // Razor still HTML-encodes this plain string when rendering it in <pre>.
            return JsonSerializer.Serialize(document.RootElement, DisplayJsonOptions);
        }
        catch (JsonException)
        {
            // Invalid JSON and truncated log bodies remain readable as their original text.
            return body;
        }
    }
}