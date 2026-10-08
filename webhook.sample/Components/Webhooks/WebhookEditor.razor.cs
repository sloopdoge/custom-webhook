using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookEditor
{
    private static readonly string[] TabNames = ["Основне", "Запит", "Відповідь", "Журнал запитів"];
    private readonly ElementReference[] tabButtons = new ElementReference[4];
    private int activeTab;
    private Guid? previousSelectedId;
    private string? previousResponseValidationError;

    [Parameter] public string? LogPath { get; set; }
    [Parameter] public string? LogMethod { get; set; }

    protected override void OnParametersSet()
    {
        if (SelectedId != previousSelectedId) activeTab = 0;
        if (ResponseValidationError is not null && ResponseValidationError != previousResponseValidationError)
            activeTab = 2;
        previousSelectedId = SelectedId;
        previousResponseValidationError = ResponseValidationError;
    }

    private async Task HandleTabKeyAsync(KeyboardEventArgs e, int index)
    {
        var next = e.Key switch
        {
            "ArrowRight" => (index + 1) % TabNames.Length,
            "ArrowLeft" => (index + TabNames.Length - 1) % TabNames.Length,
            "Home" => 0,
            "End" => TabNames.Length - 1,
            _ => -1
        };
        if (next < 0) return;
        activeTab = next;
        await tabButtons[next].FocusAsync(preventScroll: true);
    }

    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public Guid? SelectedId { get; set; }
    [Parameter] public string? SavedName { get; set; }
    [Parameter] public string? ResponseValidationError { get; set; }
    [Parameter] public bool Dirty { get; set; }
    [Parameter] public bool Busy { get; set; }
    [Parameter] public bool Loading { get; set; }
    [Parameter] public bool ConfirmingDelete { get; set; }
    [Parameter] public EventCallback Changed { get; set; }
    [Parameter] public EventCallback Saved { get; set; }
    [Parameter] public EventCallback Reset { get; set; }
    [Parameter] public EventCallback Deleted { get; set; }
    [Parameter] public EventCallback DeleteRequested { get; set; }
    [Parameter] public EventCallback DeleteCanceled { get; set; }
}