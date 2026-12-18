using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using webhook.sample.domain.Models;

namespace webhook.sample.application.Abstractions;

// Substitutes request parameters into scalar values of the configured response body.
// The configured value stays as a fallback when a query parameter is missing or cannot be converted.
public static class WebhookResponseTemplate
{
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    public static void Validate(string bodyJson, IReadOnlyList<ResponseParameterBinding> bindings,
        IEnumerable<string> parameterNames)
    {
        if (bindings.Count == 0) return;
        var names = parameterNames.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var body = JsonNode.Parse(bodyJson);
        foreach (var binding in bindings)
        {
            if (binding is null || string.IsNullOrWhiteSpace(binding.Parameter) || binding.Path is null)
                throw new ArgumentException("Некоректна прив’язка параметра в тілі відповіді.");
            if (!names.Contains(binding.Parameter))
                throw new ArgumentException(
                    $"Параметра '{binding.Parameter}' немає у шляху вебхука. Оберіть інший або введіть значення вручну.");
            if (Resolve(body, binding.Path) is not JsonValue value || !IsScalar(value.GetValueKind()))
                throw new ArgumentException(
                    $"Параметр '{binding.Parameter}' можна підставити лише в текст, число або true/false.");
        }

        if (bindings.GroupBy(x => x.Path, StringComparer.Ordinal).Any(x => x.Count() > 1))
            throw new ArgumentException("Одне значення тіла відповіді може брати лише один параметр.");
    }

    public static string Apply(string bodyJson, IReadOnlyList<ResponseParameterBinding> bindings,
        IReadOnlyDictionary<string, string> values)
    {
        if (bindings.Count == 0) return bodyJson;
        var body = JsonNode.Parse(bodyJson);
        foreach (var binding in bindings)
        {
            if (!values.TryGetValue(binding.Parameter, out var text) ||
                Resolve(body, binding.Path) is not JsonValue current)
                continue;

            JsonNode? replacement = current.GetValueKind() switch
            {
                JsonValueKind.String => JsonValue.Create(text),
                JsonValueKind.Number when decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out var number) => JsonValue.Create(number),
                JsonValueKind.True or JsonValueKind.False when bool.TryParse(text, out var flag) =>
                    JsonValue.Create(flag),
                _ => null
            };
            if (replacement is null) continue;

            switch (current.Parent)
            {
                case JsonObject parent:
                    parent[current.GetPropertyName()] = replacement;
                    break;
                case JsonArray parent:
                    parent[current.GetElementIndex()] = replacement;
                    break;
                default:
                    body = replacement;
                    break;
            }
        }

        return body?.ToJsonString(Indented) ?? "null";
    }

    private static bool IsScalar(JsonValueKind kind) =>
        kind is JsonValueKind.String or JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False;

    // RFC 6901 JSON Pointer; returns null for missing paths and JSON null values.
    private static JsonNode? Resolve(JsonNode? node, string pointer)
    {
        if (pointer.Length == 0) return node;
        if (!pointer.StartsWith('/')) return null;
        foreach (var raw in pointer[1..].Split('/'))
        {
            var token = raw.Replace("~1", "/").Replace("~0", "~");
            node = node switch
            {
                JsonObject value => value.TryGetPropertyValue(token, out var child) ? child : null,
                JsonArray value when int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture,
                    out var index) && index < value.Count => value[index],
                _ => null
            };
            if (node is null) return null;
        }

        return node;
    }
}