using Microsoft.AspNetCore.Components;
using webhook.sample.application.Abstractions;
using webhook.sample.domain.Models;

namespace webhook.sample.Components;

public partial class WebhookLogs : IAsyncDisposable
{
    [Inject] private WebhookRequestLogStore LogStore { get; set; } = default!;
    private static int Capacity => WebhookRequestLogStore.Capacity;

    [Parameter] public string? Path { get; set; }
    [Parameter] public string? Method { get; set; }
    private bool showAll;
    private bool disposed;
    private long version = -1;
    private IReadOnlyList<WebhookRequestLog> entries = [];
    private readonly CancellationTokenSource stopping = new();
    private Task? refreshTask;

    private IEnumerable<WebhookRequestLog> FilteredEntries => showAll
        ? entries
        : entries.Where(entry =>
            Path is not null && entry.Method == Method &&
            "/" + entry.Path.Trim().Trim('/').ToLowerInvariant() == Path);

    protected override void OnInitialized() => Refresh();

    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) refreshTask = RefreshLoopAsync();
        return Task.CompletedTask;
    }

    private bool Refresh()
    {
        var snapshot = LogStore.Snapshot();
        if (version == snapshot.Version) return false;
        version = snapshot.Version;
        entries = snapshot.Entries;
        return true;
    }

    private async Task RefreshLoopAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        try
        {
            while (await timer.WaitForNextTickAsync(stopping.Token))
                await InvokeAsync(() =>
                {
                    if (!disposed && Refresh()) StateHasChanged();
                });
        }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        await stopping.CancelAsync();
        if (refreshTask is not null) await refreshTask;
        stopping.Dispose();
    }
}