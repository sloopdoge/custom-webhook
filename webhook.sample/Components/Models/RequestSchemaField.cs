using System.Text.Json;

namespace webhook.sample.Components.Models;

public sealed record RequestSchemaField(string Name, string Type)
{
    public static IReadOnlyList<RequestSchemaField> FromSchema(string schemaJson)
    {
        try
        {
            using var document = JsonDocument.Parse(schemaJson);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
                return [];
            if (root.TryGetProperty("type", out var rootType) && rootType.ValueKind == JsonValueKind.String &&
                rootType.GetString() != "object") return [];

            return properties.EnumerateObject().Select(property =>
            {
                var type = "будь-який тип";
                if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    if (property.Value.TryGetProperty("type", out var value))
                        type = value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();
                    else if (property.Value.TryGetProperty("properties", out _)) type = "object";
                    else if (property.Value.TryGetProperty("items", out _)) type = "array";
                }

                return new RequestSchemaField(property.Name, type);
            }).Where(field => !string.IsNullOrWhiteSpace(field.Name)).DistinctBy(field => field.Name).ToArray();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}