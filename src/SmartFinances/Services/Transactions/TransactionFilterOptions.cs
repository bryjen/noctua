namespace SmartFinances.Services.Transactions;

public record TransactionFilterOptions
{
    public string? SearchQuery { get; init; }
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public List<string> DetailedCategories { get; init; } = [];  // Plaid detailed category enum names (e.g., "FOOD_AND_DRINK_GROCERIES")
    public decimal? AmountMin { get; init; }
    public decimal? AmountMax { get; init; }
    public string? Type { get; init; }       // null = all, "Inflow", "Outflow"
    public bool? Pending { get; init; }      // null = all, true = pending, false = settled
    public List<string> Channels { get; init; } = []; // "online", "in store", "other"
}
