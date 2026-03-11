namespace SmartFinances.Web.Models.Plaid;

public sealed class DetachedPlaidItem
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public required string PlaidItemId { get; set; }
    public required string AccessToken { get; set; }
    public string? InstitutionName { get; set; }
    public DateTime DetachedAtUtc { get; set; }
}

public sealed class PlaidItem
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public required string PlaidItemId { get; set; }
    public required string AccessToken { get; set; }
    public string? Cursor { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? InstitutionName { get; set; }
    public bool InitialUpdateComplete { get; set; }
    public bool HistoricalUpdateComplete { get; set; }
    public DateTimeOffset? LastWebhookReceivedAt { get; set; }
}

public class PlaidSyncRecord
{
    public int Id { get; set; }
    public int PlaidItemFk { get; set; }
    public required string PlaidItemId { get; set; }
    public virtual PlaidItem PlaidItem { get; set; } = null!;
    public DateTimeOffset SyncedAt { get; set; }
    public DateOnly? FetchRangeStart { get; set; }
    public DateOnly? FetchRangeEnd { get; set; }
    public int Added { get; set; }
    public int Modified { get; set; }
    public int Removed { get; set; }
    public int TotalFetched { get; set; }
    public int BatchCount { get; set; }
    public string? Cursor { get; set; }
    public bool HasMore { get; set; }
    public string? Trigger { get; set; }
    public long? DurationMs { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class PlaidAccount
{
    public int Id { get; set; }
    public int PlaidItemFk { get; set; }
    public required string PlaidAccountId { get; set; }
    public required string Name { get; set; }
    public string? OfficialName { get; set; }
    public string? Mask { get; set; }
    public required string Type { get; set; }
    public string? Subtype { get; set; }
    public decimal? CurrentBalance { get; set; }
    public decimal? AvailableBalance { get; set; }
    public string? Currency { get; set; }
}
