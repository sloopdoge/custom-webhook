using System.Text.Json;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Models;

public sealed class RuleDraft
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Field { get; set; } = "";
    public string Value { get; set; } = "";
    public bool IsJson { get; set; }
    public bool IgnoreCase { get; set; }

    public RequestFieldRule ToRule()
    {
        if (!IsJson) return new(Field, JsonSerializer.SerializeToElement(Value), IgnoreCase);
        try
        {
            using var document = JsonDocument.Parse(Value);
            return new(Field, document.RootElement.Clone());
        }
        catch (JsonException)
        {
            throw new ArgumentException($"Правило для поля '{Field}': введіть коректне JSON-значення.");
        }
    }

    public static RuleDraft From(RequestFieldRule rule) => new()
    {
        Field = rule.Field, IgnoreCase = rule.IgnoreCase,
        IsJson = rule.ExpectedValue.ValueKind != JsonValueKind.String,
        Value = rule.ExpectedValue.ValueKind == JsonValueKind.String
            ? rule.ExpectedValue.GetString()!
            : rule.ExpectedValue.GetRawText()
    };
}