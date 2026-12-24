using System.Collections.Concurrent;
using System.Text.Json.Serialization;

namespace SmartFinances.Services.Plaid.Webhooks;

public sealed class PlaidTransactionsWebhook
{
    [JsonPropertyName("webhook_type")]
    public string? WebhookType { get; init; }

    [JsonPropertyName("webhook_code")]
    public string? WebhookCode { get; init; }

    [JsonPropertyName("item_id")]
    public string? ItemId { get; init; }

    [JsonPropertyName("initial_update_complete")]
    public bool? InitialUpdateComplete { get; init; }

    [JsonPropertyName("historical_update_complete")]
    public bool? HistoricalUpdateComplete { get; init; }

    [JsonPropertyName("environment")]
    public string? Environment { get; init; }
}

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
