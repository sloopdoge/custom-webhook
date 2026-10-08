using Microsoft.AspNetCore.Components;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookRequestSettings
{
    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public EventCallback Changed { get; set; }

    private async Task AddRuleAsync()
    {
        Draft.Rules.Add(new());
        await Changed.InvokeAsync();
    }

    private async Task RemoveRuleAsync(RuleDraft rule)
    {
        Draft.Rules.Remove(rule);
        await Changed.InvokeAsync();
    }
}