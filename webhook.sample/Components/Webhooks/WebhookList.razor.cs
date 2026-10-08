using Microsoft.AspNetCore.Components;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookList
{
    [Parameter] public IReadOnlyList<WebhookConfigurationView> Items { get; set; } = [];
    [Parameter] public Guid? SelectedId { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public bool Disabled { get; set; }
    [Parameter] public EventCallback<WebhookConfigurationView> Selected { get; set; }
    private string search = "";

    private IEnumerable<WebhookConfigurationView> FilteredItems => Items.Where(x =>
        x.Configuration.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
        x.Configuration.Path.Contains(search, StringComparison.OrdinalIgnoreCase));
}