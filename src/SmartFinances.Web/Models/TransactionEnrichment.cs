namespace SmartFinances.Web.Models;

public class TransactionEnrichment
{
    public int Id { get; set; }
    public int TransactionId { get; set; }
    public string? Notes { get; set; }
    public string? Tags { get; set; }
    public string? BudgetCategory { get; set; }
    public bool IsRecurring { get; set; }
    public string? RecurringFrequency { get; set; }
    public bool IsIgnored { get; set; }
    public bool ExcludeFromBudget { get; set; }
    public int? LinkedGoalId { get; set; }
    public DateTime? EnrichedAt { get; set; }
    public string? EnrichmentSource { get; set; }
    public bool UserOverride { get; set; }
}
