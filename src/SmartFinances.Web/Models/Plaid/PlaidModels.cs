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
