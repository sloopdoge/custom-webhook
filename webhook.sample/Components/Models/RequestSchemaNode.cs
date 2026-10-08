using System.Text.Json;
using System.Text.Json.Nodes;

namespace webhook.sample.Components.Models;

public sealed class RequestSchemaNode
{
    public static readonly string[] Types =
        ["any", "string", "number", "integer", "boolean", "object", "array", "null"];

    private JsonObject source = new();
    private readonly List<string> otherRequired = [];
    public string Name { get; set; } = "";
    public string Type { get; private set; } = "any";
    public bool Required { get; set; }
    public bool Nullable { get; set; }
    public List<RequestSchemaNode> Properties { get; } = [];
    public RequestSchemaNode? Item { get; private set; }

    public static RequestSchemaNode Parse(string json) => Read(JsonNode.Parse(json));

    private static RequestSchemaNode Read(JsonNode? json)
    {
        if (json is not JsonObject schema)
            throw new NotSupportedException("Схеми true/false не підтримуються конструктором.");
        var node = new RequestSchemaNode { source = (JsonObject)schema.DeepClone() };
        if (schema["type"] is JsonValue type && type.TryGetValue<string>(out var name) && name != "any" &&
            Types.Contains(name))
            node.Type = name;
        else if (schema["type"] is JsonArray typeArray && typeArray.Count == 2 &&
                 typeArray.All(value =>
                     value is JsonValue item && item.TryGetValue<string>(out var text) && text != "any" &&
                     Types.Contains(text)))
        {
            var names = typeArray.Select(value => value!.GetValue<string>()).ToArray();
            if (!names.Contains("null") || names.Distinct().Count() != 2)
                throw new NotSupportedException("Конструктор підтримує один тип із необов’язковим null.");
            node.Type = names.Single(value => value != "null");
            node.Nullable = true;
        }
        else if (schema.ContainsKey("type"))
            throw new NotSupportedException("Схеми з кількома типами не підтримуються конструктором.");
        else if (schema.ContainsKey("properties")) node.Type = "object";
        else if (schema.ContainsKey("items")) node.Type = "array";

        // Conditional schemas and tuple arrays cannot be faithfully represented by this tree.
        if (schema.ContainsKey("prefixItems") || schema["items"] is JsonArray ||
            new[] { "$ref", "allOf", "anyOf", "oneOf", "not", "if", "then", "else" }.Any(schema.ContainsKey))
            throw new NotSupportedException("Ця схема містить посилання, умови або альтернативні структури.");

        var required = schema["required"]?.AsArray().Select(x => x!.GetValue<string>()).ToList() ?? [];
        if (schema["properties"] is JsonObject properties)
            foreach (var property in properties)
            {
                var child = Read(property.Value);
                child.Name = property.Key;
                child.Required = required.Contains(property.Key);
                node.Properties.Add(child);
            }

        node.otherRequired.AddRange(required.Where(x => node.Properties.All(p => p.Name != x)));
        if (node.Type == "array") node.Item = schema.ContainsKey("items") ? Read(schema["items"]) : new();
        return node;
    }

    public void ChangeType(string type)
    {
        if (Type == type || !Types.Contains(type)) return;
        // Remove constraints tied to the old type when selecting a different type.
        foreach (var keyword in new[]
                 {
                     "properties", "required", "additionalProperties", "patternProperties",
                     "dependentRequired", "dependentSchemas", "propertyNames", "minProperties", "maxProperties",
                     "items", "contains", "minContains", "maxContains", "minItems", "maxItems", "uniqueItems",
                     "minLength", "maxLength", "pattern", "format", "minimum", "maximum", "exclusiveMinimum",
                     "exclusiveMaximum", "multipleOf", "enum", "const"
                 })
            source.Remove(keyword);
        Properties.Clear();
        otherRequired.Clear();
        Item = type == "array" ? new() : null;
        Type = type;
        if (type is "any" or "null") Nullable = false;
        source["type"] = type;
    }

    public void AddProperty()
    {
        var index = Properties.Count + 1;
        while (Properties.Any(p => p.Name == $"field_{index}")) index++;
        var child = new RequestSchemaNode { Name = $"field_{index}" };
        child.ChangeType("string");
        Properties.Add(child);
    }

    public IEnumerable<string> Validate(string path = "$")
    {
        if (Type == "object")
        {
            if (Properties.Any(p => string.IsNullOrWhiteSpace(p.Name)))
                yield return $"{path}: вкажіть назву кожного поля.";
            if (Properties.GroupBy(p => p.Name, StringComparer.Ordinal).Any(g => g.Count() > 1))
                yield return $"{path}: назви полів мають бути унікальними.";
            foreach (var child in Properties)
            foreach (var error in child.Validate($"{path}.{child.Name}"))
                yield return error;
        }

        if (Type == "array" && Item is not null)
            foreach (var error in Item.Validate($"{path}[]"))
                yield return error;
    }

    public JsonObject ToJson()
    {
        var json = (JsonObject)source.DeepClone();
        if (Type == "any") json.Remove("type");
        else if (source.ContainsKey("type") || Nullable)
            json["type"] = Nullable
                ? new JsonArray(JsonValue.Create(Type), JsonValue.Create("null"))
                : JsonValue.Create(Type);
        if (Type == "object")
        {
            var properties = new JsonObject();
            foreach (var child in Properties) properties.Add(child.Name, child.ToJson());
            json["properties"] = properties;
            var required = otherRequired.Concat(Properties.Where(p => p.Required).Select(p => p.Name)).Distinct()
                .ToArray();
            if (required.Length > 0)
                json["required"] = new JsonArray(required.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
            else json.Remove("required");
        }

        if (Type == "array") json["items"] = Item!.ToJson();
        return json;
    }

    public string Serialize() => ToJson().ToJsonString(new JsonSerializerOptions { WriteIndented = true });
}