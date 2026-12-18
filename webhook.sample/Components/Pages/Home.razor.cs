using System.Text.Json;
using Microsoft.AspNetCore.Components;
using webhook.sample.application.Interfaces;
using webhook.sample.Components.Models;
using webhook.sample.domain.Models;

namespace webhook.sample.Components.Pages;

public partial class Home
{
    [Inject] private IServiceScopeFactory ScopeFactory { get; set; } = default!;
    [Inject] private ILogger<Home> Logger { get; set; } = default!;

    private IReadOnlyList<WebhookConfigurationView> items = [];
    private WebhookConfigurationView? savedDraft;
    private Guid? selectedId;
    private WebhookDraft draft = new();
    private string? error;
    private string? responseValidationError;
    private string? message;
    private int messageVersion;
    private bool loading = true, busy, dirty, confirmingDelete;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await using var scope = ScopeFactory.CreateAsyncScope();
            items = await scope.ServiceProvider.GetRequiredService<IWebhookConfigurationService>().ListAsync();
            if (items.Count > 0) Select(items[0]);
        }
        catch (Exception ex)
        {
            ReportError(ex, "Не вдалося завантажити вебхуки.");
        }
        finally
        {
            loading = false;
        }
    }

    private void Select(WebhookConfigurationView item)
    {
        selectedId = item.Id;
        savedDraft = item;
        draft = WebhookDraft.From(item.Configuration);
        ClearState();
    }

    private void NewWebhook()
    {
        selectedId = null;
        savedDraft = null;
        draft = new();
        ClearState();
    }

    private void ClearState()
    {
        dirty = false;
        confirmingDelete = false;
        error = null;
        responseValidationError = null;
        message = null;
    }

    private void MarkDirty()
    {
        dirty = true;
        error = null;
        responseValidationError = null;
        message = null;
        confirmingDelete = false;
    }

    private void ResetDraft()
    {
        if (savedDraft is null) NewWebhook();
        else Select(savedDraft);
    }

    private async Task SaveAsync()
    {
        if (busy) return;
        busy = true;
        error = null;
        responseValidationError = null;
        message = null;
        confirmingDelete = false;
        try
        {
            // A separate scope prevents a long-lived Blazor circuit from sharing a DbContext between operations.
            await using var scope = ScopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IWebhookConfigurationService>();
            var configuration = draft.ToConfiguration();
            var saved = selectedId is { } id
                ? await service.UpdateAsync(id, configuration)
                : await service.CreateAsync(configuration);
            if (saved is null)
            {
                error = "Вебхук уже видалено. Оновіть сторінку.";
                return;
            }

            Select(saved);
            ShowMessage("Конфігурацію збережено.");
            items = await service.ListAsync();
        }
        catch (Exception ex)
        {
            ReportError(ex, "Не вдалося зберегти конфігурацію.");
        }
        finally
        {
            busy = false;
        }
    }

    private async Task DeleteAsync()
    {
        if (busy || selectedId is null) return;
        busy = true;
        error = null;
        responseValidationError = null;
        message = null;
        try
        {
            await using var scope = ScopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IWebhookConfigurationService>();
            await service.DeleteAsync(selectedId.Value);
            items = await service.ListAsync();
            if (items.Count > 0) Select(items[0]);
            else NewWebhook();
            ShowMessage("Вебхук видалено.");
        }
        catch (Exception ex)
        {
            ReportError(ex, "Не вдалося видалити вебхук.");
        }
        finally
        {
            busy = false;
            confirmingDelete = false;
        }
    }

    // A new key re-creates the toast element, so its CSS animation replays even for the same text.
    private void ShowMessage(string text)
    {
        message = text;
        messageVersion++;
    }

    private void ReportError(Exception ex, string fallback)
    {
        if (ex is ArgumentException { ParamName: "responseBody" }) responseValidationError = ex.Message;
        if (ex is ArgumentException or JsonException)
            Logger.LogInformation("Webhook configuration validation failed: {Reason}", ex.Message);
        else
            Logger.LogError(ex, "Webhook configuration operation failed");
        error = ex is ArgumentException or JsonException or InvalidOperationException
            ? $"{fallback} {ex.Message}"
            : $"{fallback} Перевірте JSON-схеми та доступність бази даних.";
    }
}