using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Models;

public sealed class JsonValueNode
{
    public static readonly string[] Types = ["string", "number", "boolean", "null", "object", "array"];
    public string Name { get; set; } = "";
    public string Type { get; private set; } = "string";
    public string Text { get; set; } = "";
    public List<JsonValueNode> Children { get; } = [];

    // Request parameter substituted for this value at runtime; Text stays as the fallback value.
    public string? Parameter { get; set; }

    public bool IsScalar => Type is "string" or "number" or "boolean";

    // Schema this node follows; null when the value is edited freely.
    public RequestSchemaNode? Schema { get; private set; }

    // A bound node takes its type and object fields from the schema; only values are edited.
    public bool IsBound => Schema is not null;

    // Rebuilds a value so it matches the schema, keeping values of fields that still fit.
    public static JsonValueNode Conform(JsonValueNode? existing, RequestSchemaNode schema)
    {
        if (schema.Type == "any")
        {
            var free = existing ?? new JsonValueNode();
            free.Unbind();
            return free;
        }

        var type = ToValueType(schema.Type);
        JsonValueNode node;
        if (existing is not null && (existing.Type == type || (existing.Type == "null" && schema.Nullable)))
            node = existing;
        else
        {
            node = new JsonValueNode();
            node.ChangeType(schema.Nullable ? "null" : type);
        }

        node.Schema = schema;
        node.FillFromSchema();
        return node;
    }

    public static string ToValueType(string schemaType) => schemaType == "integer" ? "number" : schemaType;

    public static JsonValueNode Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return Read(document.RootElement);
    }

    private static JsonValueNode Read(JsonElement value)
    {
        var node = new JsonValueNode();
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                node.Type = "object";
                foreach (var property in value.EnumerateObject())
                {
                    var child = Read(property.Value);
                    child.Name = property.Name;
                    node.Children.Add(child);
                }

                break;
            case JsonValueKind.Array:
                node.Type = "array";
                node.Children.AddRange(value.EnumerateArray().Select(Read));
                break;
            case JsonValueKind.String:
                node.Text = value.GetString()!;
                break;
            case JsonValueKind.Number:
                node.Type = "number";
                node.Text = value.GetRawText();
                break;
            case JsonValueKind.True:
            case JsonValueKind.False:
                node.Type = "boolean";
                node.Text = value.ValueKind == JsonValueKind.True ? "true" : "false";
                break;
            case JsonValueKind.Null:
                node.Type = "null";
                break;
        }

        return node;
    }

    public void ChangeType(string type)
    {
        if (type == Type || !Types.Contains(type)) return;
        Type = type;
        Children.Clear();
        Text = type switch { "number" => "0", "boolean" => "false", _ => "" };
        Parameter = null;
        FillFromSchema();
    }

    public void AddChild()
    {
        if (Type == "array" && Schema?.Item is { } item)
        {
            Children.Add(Conform(null, item));
            return;
        }

        var index = Children.Count + 1;
        while (Children.Any(child => child.Name == $"field_{index}")) index++;
        Children.Add(new() { Name = Type == "object" ? $"field_{index}" : "" });
    }

    public void ApplyBindings(IEnumerable<ResponseParameterBinding> bindings)
    {
        foreach (var binding in bindings)
            if (Find(binding.Path) is { IsScalar: true } node)
                node.Parameter = binding.Parameter;
    }

    public List<ResponseParameterBinding> CollectBindings()
    {
        var bindings = new List<ResponseParameterBinding>();
        Collect("", bindings);
        return bindings;
    }

    private void Collect(string pointer, List<ResponseParameterBinding> bindings)
    {
        if (Parameter is not null && IsScalar) bindings.Add(new(pointer, Parameter));
        for (var i = 0; i < Children.Count; i++)
            Children[i].Collect(pointer + "/" + (Type == "array"
                ? i.ToString(CultureInfo.InvariantCulture)
                : Children[i].Name.Replace("~", "~0").Replace("/", "~1")), bindings);
    }

    // RFC 6901 JSON Pointer, matching the paths produced by CollectBindings.
    private JsonValueNode? Find(string pointer)
    {
        if (pointer.Length == 0) return this;
        if (!pointer.StartsWith('/')) return null;
        var node = this;
        foreach (var raw in pointer[1..].Split('/'))
        {
            var token = raw.Replace("~1", "/").Replace("~0", "~");
            node = node.Type switch
            {
                "object" => node.Children.FirstOrDefault(x => x.Name == token),
                "array" when int.TryParse(token, NumberStyles.None, CultureInfo.InvariantCulture, out var index) &&
                             index < node.Children.Count => node.Children[index],
                _ => null
            };
            if (node is null) return null;
        }

        return node;
    }

    private void FillFromSchema()
    {
        if (Schema is null) return;
        var existing = Children.ToList();
        Children.Clear();
        if (Type == "object")
            foreach (var property in Schema.Properties)
            {
                var child = Conform(existing.FirstOrDefault(x => x.Name == property.Name), property);
                child.Name = property.Name;
                Children.Add(child);
            }
        else if (Type == "array" && Schema.Item is { } item)
            Children.AddRange(existing.Select(x => Conform(x, item)));
        else
            Children.AddRange(existing);
    }

    private void Unbind()
    {
        Schema = null;
        foreach (var child in Children) child.Unbind();
    }

    public IEnumerable<string> Validate(string path = "$")
    {
        if (Type == "number" && !IsNumber(Text))
            yield return $"{path}: введіть коректне число з крапкою як десятковим роздільником.";
        if (Type == "object")
        {
            if (Children.Any(child => string.IsNullOrWhiteSpace(child.Name)))
                yield return $"{path}: вкажіть назву кожного поля відповіді.";
            if (Children.GroupBy(child => child.Name, StringComparer.Ordinal).Any(group => group.Count() > 1))
                yield return $"{path}: назви полів відповіді мають бути унікальними.";
        }

        for (var i = 0; i < Children.Count; i++)
            foreach (var error in Children[i].Validate(Type == "array" ? $"{path}[{i}]" : $"{path}.{Children[i].Name}"))
                yield return error;
    }

    private static bool IsNumber(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return document.RootElement.ValueKind == JsonValueKind.Number;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public JsonNode? ToJson()
    {
        switch (Type)
        {
            case "object":
                var properties = new JsonObject();
                foreach (var child in Children) properties.Add(child.Name, child.ToJson());
                return properties;
            case "array": return new JsonArray(Children.Select(child => child.ToJson()).ToArray());
            case "number": return JsonNode.Parse(Text);
            case "boolean": return JsonValue.Create(Text == "true");
            case "null": return null;
            default: return JsonValue.Create(Text);
        }
    }

    public string Serialize() => ToJson()?.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) ?? "null";
}