using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using webhook.sample.Components.Models;

namespace webhook.sample.Components.Webhooks;

public partial class WebhookBasicSettings : IAsyncDisposable
{
    [Parameter] [EditorRequired] public WebhookDraft Draft { get; set; } = default!;
    [Parameter] public EventCallback Changed { get; set; }
    [Inject] private IJSRuntime JS { get; set; } = default!;
    private static readonly string[] Methods = ["GET", "POST", "PUT", "PATCH", "DELETE"];
    private bool showToken;
    private ElementReference pathField;
    private IJSObjectReference? module;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            module ??= await JS.InvokeAsync<IJSObjectReference>("import",
                "./" + Assets["Components/Webhooks/WebhookBasicSettings.razor.js"]);
            // Blazor sets the input value without an input event, so refresh the highlight after every render.
            await module.InvokeVoidAsync("highlightPath", pathField);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (module is not null) await module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
    }
}