using System.Text.Json;
using System.Text.Json.Nodes;

namespace webhook.sample.Components.Models;

public sealed class JsonValueNode
{
    public static readonly string[] Types = ["string", "number", "boolean", "null", "object", "array"];
    public string Name { get; set; } = "";
    public string Type { get; private set; } = "string";
    public string Text { get; set; } = "";
    public List<JsonValueNode> Children { get; } = [];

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
    }

    public void AddChild()
    {
        var index = Children.Count + 1;
        while (Children.Any(child => child.Name == $"field_{index}")) index++;
        Children.Add(new() { Name = Type == "object" ? $"field_{index}" : "" });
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