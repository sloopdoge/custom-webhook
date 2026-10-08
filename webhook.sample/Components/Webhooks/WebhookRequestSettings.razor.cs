using Microsoft.AspNetCore.Components;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookRequestSettings
{
    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public EventCallback Changed { get; set; }
    private IReadOnlyList<RequestSchemaField> Fields { get; set; } = [];

    protected override void OnParametersSet() => Fields = RequestSchemaField.FromSchema(Draft.RequestSchemaJson);

    private async Task AddRuleAsync()
    {
        var field = Fields.FirstOrDefault(field => Draft.Rules.All(rule => rule.Field != field.Name));
        if (field is null) return;
        Draft.Rules.Add(new() { Field = field.Name });
        await Changed.InvokeAsync();
    }

    private async Task RemoveRuleAsync(RuleDraft rule)
    {
        Draft.Rules.Remove(rule);
        await Changed.InvokeAsync();
    }
}