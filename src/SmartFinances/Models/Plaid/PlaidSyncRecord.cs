namespace SmartFinances.Models.Plaid;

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
