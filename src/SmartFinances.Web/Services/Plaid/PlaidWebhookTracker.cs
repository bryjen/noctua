using System.Collections.Concurrent;
using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Singleton service that keeps an in-memory history of received Plaid webhooks for debugging.
/// </summary>
public sealed class PlaidWebhookTracker
{
    private readonly ConcurrentQueue<WebhookEvent> _webhooks = new();
    private const int MaxHistory = 50;

    public event Action? OnWebhooksUpdated;

    public void RecordWebhook(PlaidTransactionsWebhook payload, string rawJson)
    {
        var entry = new WebhookEvent
        {
            ReceivedAt = DateTimeOffset.UtcNow,
            Payload = payload,
            RawJson = rawJson
        };

        _webhooks.Enqueue(entry);

        while (_webhooks.Count > MaxHistory)
        {
            _webhooks.TryDequeue(out _);
        }

        OnWebhooksUpdated?.Invoke();
    }

    public IReadOnlyList<WebhookEvent> GetRecentWebhooks()
    {
        return _webhooks.OrderByDescending(w => w.ReceivedAt).ToList();
    }
}

public sealed class WebhookEvent
{
    public DateTimeOffset ReceivedAt { get; init; }
    public required PlaidTransactionsWebhook Payload { get; init; }
    public required string RawJson { get; init; }
}
