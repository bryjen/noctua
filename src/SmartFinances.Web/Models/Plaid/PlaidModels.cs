namespace SmartFinances.Web.Models.Plaid;

public sealed class User
{
    public int Id { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class PlaidItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string PlaidItemId { get; set; }
    public required string AccessToken { get; set; }
    public string? Cursor { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? InstitutionName { get; set; }
}

public class PlaidSyncRecord
{
    public int Id { get; set; }
    public int PlaidItemFk { get; set; }
    public DateTimeOffset SyncedAt { get; set; }
    public DateOnly? FetchRangeStart { get; set; }
    public DateOnly? FetchRangeEnd { get; set; }
    public int Added { get; set; }
    public int Modified { get; set; }
    public int Removed { get; set; }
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
