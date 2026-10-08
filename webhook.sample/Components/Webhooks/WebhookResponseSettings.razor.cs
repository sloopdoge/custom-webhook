using Microsoft.AspNetCore.Components;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookResponseSettings
{
    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public EventCallback Changed { get; set; }
    [Parameter] public string? ValidationError { get; set; }
}