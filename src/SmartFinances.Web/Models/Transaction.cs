namespace SmartFinances.Web.Models;

public class Transaction
{
    public int Id { get; set; }
    public string? Filter { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string SubDescription { get; set; } = string.Empty;
    public string? Merchant { get; set; }
    public string? Category { get; set; }
    public Plaid.PlaidPrimaryCategory PlaidPrimaryCategory { get; set; } = Plaid.PlaidPrimaryCategory.Unknown;
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal Balance { get; set; }
    public bool Pending { get; set; }
    public DateOnly? AuthorizedDate { get; set; }
    public string? PaymentChannel { get; set; }
    public string? Currency { get; set; }
    public string? DetailedCategory { get; set; }
    public Plaid.PlaidDetailedCategory PlaidDetailedCategory { get; set; } = Plaid.PlaidDetailedCategory.Unknown;
    public string? RawPrimaryCategory { get; set; }
    public string? RawDetailedCategory { get; set; }
    public ConfidenceLevel? ConfidenceLevel { get; set; }
    public string? LogoUrl { get; set; }
    public string? Website { get; set; }
    public string? NameClean { get; set; }
}
