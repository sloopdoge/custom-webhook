using webhook.sample.domain.Models;

namespace webhook.sample.application.Abstractions;

// Singleton, process-local storage. No database or file persistence.
public sealed class WebhookRequestLogStore
{
    public const int Capacity = 500;
    public const int MaxTextLength = 16_384;
    private readonly object gate = new();
    private readonly Queue<WebhookRequestLog> entries = new();
    private long version;

    public static string Limit(string value) => value.Length <= MaxTextLength
        ? value
        : value[..MaxTextLength] + "\n… [обрізано]";

    public void Add(WebhookRequestLog entry)
    {
        // Enforce the size limit at the storage boundary for every caller.
        entry = entry with
        {
            Path = Limit(entry.Path), QueryString = Limit(entry.QueryString),
            RequestHeaders = Limit(entry.RequestHeaders), RequestBody = Limit(entry.RequestBody),
            ResponseBody = Limit(entry.ResponseBody)
        };
        lock (gate)
        {
            if (entries.Count == Capacity) entries.Dequeue();
            entries.Enqueue(entry);
            version++;
        }
    }

    public (long Version, IReadOnlyList<WebhookRequestLog> Entries) Snapshot()
    {
        lock (gate) return (version, entries.Reverse().ToArray());
    }
}