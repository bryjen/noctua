namespace SmartFinances.Web.Models.Plaid;

/// <summary>
/// Summary of a Plaid sync execution stored and shown in SmartFinances.
/// </summary>
public sealed record PlaidSyncInfo(
    string? InstitutionName,
    DateTimeOffset? LastSyncedAt,
    DateOnly? FetchRangeStart,
    DateOnly? FetchRangeEnd,
    int Added,
    int Modified,
    int Removed,
    int TotalFetched,
    int BatchCount,
    string? Cursor = null,
    bool HasMore = false,
    string? Trigger = null,
    long? DurationMs = null,
    string? ErrorMessage = null);

/// <summary>
/// View model representing a linked Plaid account as displayed in UI account lists.
/// </summary>
public sealed class LinkedAccountView
{
    public int Id { get; set; }
    public int PlaidItemFk { get; set; }
    public string? InstitutionName { get; set; }
    public required string PlaidAccountId { get; set; }
    public required string Name { get; set; }
    public string? OfficialName { get; set; }
    public string? Mask { get; set; }
    public required string Type { get; set; }
    public string? Subtype { get; set; }
    public AccountType AccountType { get; set; }
    public AccountSubtype AccountSubtype { get; set; }
    public NetClassification Classification { get; set; }
    public decimal? CurrentBalance { get; set; }
    public decimal? AvailableBalance { get; set; }
    public string? Currency { get; set; }
}
