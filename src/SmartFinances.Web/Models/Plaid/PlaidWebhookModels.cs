using System.Text.Json.Serialization;

namespace SmartFinances.Web.Models.Plaid;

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
