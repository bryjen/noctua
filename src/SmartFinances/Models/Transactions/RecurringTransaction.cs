using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;
using SmartFinances.Models.Enums.Transactions;
using SmartFinances.Models.Identity;

namespace SmartFinances.Models.Transactions;

public class RecurringTransaction
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    
    // Source tracking
    public RecurringSource Source { get; set; }
    public string? PlaidStreamId { get; set; }
    public string? PlaidAccountId { get; set; }
    
    // Core metadata (from PlaidRecurringStream)
    public string Description { get; set; } = "";
    public string? MerchantName { get; set; }
    public DateOnly FirstDate { get; set; }
    public DateOnly LastDate { get; set; }
    public DateOnly? PredictedNextDate { get; set; }
    public RecurringFrequency Frequency { get; set; } = RecurringFrequency.Unknown;
    public decimal AverageAmount { get; set; }
    public string? AverageAmountCurrency { get; set; }
    public decimal LastAmount { get; set; }
    public string? LastAmountCurrency { get; set; }
    public PersonalFinanceCategory Category { get; set; } = PersonalFinanceCategory.Unknown;
    
    // Status tracking

    /// whether to show the item to the user. allows snapshots to gracefully append to hidden items instead of creating new ones
    public bool IsActive { get; set; } = true;
    public RecurringStreamStatus Status { get; set; } = RecurringStreamStatus.Unknown;
    public bool? IsPlaidActive { get; set; }
    
    // User customization
    public bool Starred { get; set; } = false;
    public string? UserNotes { get; set; }
    
    // Audit
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? LastSyncedFromPlaidAt { get; set; }
}
