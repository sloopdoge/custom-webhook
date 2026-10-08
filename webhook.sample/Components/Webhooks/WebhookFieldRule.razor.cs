using Microsoft.AspNetCore.Components;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookFieldRule
{
    [Parameter] [EditorRequired] public RuleDraft Rule { get; set; } = default!;
    [Parameter] public IReadOnlyList<RequestSchemaField> Fields { get; set; } = [];
    [Parameter] public EventCallback Changed { get; set; }
    [Parameter] public EventCallback Removed { get; set; }

    private async Task TypeChangedAsync()
    {
        Rule.IgnoreCase = false;
        await Changed.InvokeAsync();
    }
}