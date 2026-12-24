using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;

namespace SmartFinances.Models.Transactions;

public class Transaction
{
    public Guid Id { get; set; }
    public string? PlaidTransactionId { get; set; }
    public DateTime Date { get; set; }
    public string Description { get; set; } = string.Empty;
    public string PlaidAccountId { get; set; } = string.Empty;
    public Guid? MerchantId { get; set; }
    public Merchant? Merchant { get; set; }
    public string? Category { get; set; }
    public string Type { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public bool Pending { get; set; }
    public DateOnly? AuthorizedDate { get; set; }
    public string? PaymentChannel { get; set; }
    public string? Currency { get; set; }
    public string? DetailedCategory { get; set; }
    public string? RawPrimaryCategory { get; set; }
    public string? RawDetailedCategory { get; set; }

    public Location Location { get; set; } = new();
    
    /// Timestamp of the last time this transaction was enriched. `null` if it hasn't been enriched yet.
    public DateTime? LastEnrichedAt { get; set; }
    
    /// plaid category information (primary, detailed, confidence level).
    /// stored as individual columns: PlaidPrimaryCategory, PlaidDetailedCategory, CategoryConfidenceLevel.
    public PersonalFinanceCategory PlaidCategory { get; set; } = PersonalFinanceCategory.Unknown;
}

public class Location
{
    // ReSharper disable EntityFramework.ModelValidation.UnlimitedStringLength
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public double? Long { get; set; }
    public double? Lat { get; set; }
    public string StoreNumber { get; set; } = string.Empty;
    // ReSharper restore EntityFramework.ModelValidation.UnlimitedStringLength
}

public static class TransactionExtensions
{
    
}