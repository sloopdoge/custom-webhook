using Microsoft.AspNetCore.Components;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Logs;

public partial class WebhookLogEntry
{
    [Parameter, EditorRequired] public WebhookRequestLog Entry { get; set; } = default!;
}