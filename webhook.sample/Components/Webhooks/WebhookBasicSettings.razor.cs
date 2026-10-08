using Microsoft.AspNetCore.Components;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookBasicSettings
{
    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public EventCallback Changed { get; set; }
    private static readonly string[] Methods = ["GET", "POST", "PUT", "PATCH", "DELETE"];
}