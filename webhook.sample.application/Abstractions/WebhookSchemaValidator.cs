using System.Text.Json;
using Json.Schema;

namespace webhook.sample.application.Abstractions;

public class WebhookSchemaValidator
{
    public JsonSchema Parse(string schemaJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schemaJson);
        // Build validates the schema itself; external references are not fetched.
        return JsonSchema.FromText(schemaJson);
    }

    public bool IsValid(JsonSchema schema, JsonElement value) => schema.Evaluate(value).IsValid;

    public void ValidateConfiguration(string requestSchema, string responseSchema, string responseBody)
    {
        Parse(requestSchema);
        var schema = Parse(responseSchema);
        using var body = JsonDocument.Parse(responseBody);
        var result = schema.Evaluate(body.RootElement, new EvaluationOptions { OutputFormat = OutputFormat.List });
        if (!result.IsValid)
        {
            var details = GetErrors(result).Distinct();
            throw new ArgumentException("Тіло відповіді не відповідає JSON-схемі. " + string.Join("; ", details),
                nameof(responseBody));
        }
    }

    private static IEnumerable<string> GetErrors(EvaluationResults result)
    {
        if (result.Errors is not null)
            foreach (var error in result.Errors)
                yield return $"{result.InstanceLocation} [{error.Key}]: {error.Value}";
        if (result.Details is not null)
            foreach (var detail in result.Details)
            foreach (var error in GetErrors(detail))
                yield return error;
    }
}