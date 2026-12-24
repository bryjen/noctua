using SmartFinances.Models;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Services.Transactions;

public static class TransactionFilterService
{
    public static IEnumerable<Transaction> Apply(
        IEnumerable<Transaction> source,
        TransactionFilterOptions options)
    {
        var q = source;

        // Text search across description, merchant, category
        if (!string.IsNullOrWhiteSpace(options.SearchQuery))
        {
            var term = options.SearchQuery.Trim().ToLowerInvariant();
            q = q.Where(t =>
                (t.Description?.ToLowerInvariant().Contains(term) ?? false) ||
                (t.Merchant?.Name?.ToLowerInvariant().Contains(term) ?? false) ||
                (t.Category?.ToLowerInvariant().Contains(term) ?? false) ||
                (t.DetailedCategory?.ToLowerInvariant().Contains(term) ?? false) ||
                (t.RawDetailedCategory?.ToLowerInvariant().Contains(term) ?? false));
        }

        // Date range
        if (options.DateFrom is { } from)
            q = q.Where(t => DateOnly.FromDateTime(t.Date) >= from);

        if (options.DateTo is { } to)
            q = q.Where(t => DateOnly.FromDateTime(t.Date) <= to);

        // Detailed categories (subcategories - DetailedCategory or RawDetailedCategory)
        if (options.DetailedCategories.Count > 0)
            q = q.Where(t =>
                (t.DetailedCategory != null && options.DetailedCategories.Contains(t.DetailedCategory)) ||
                (t.RawDetailedCategory != null && options.DetailedCategories.Contains(t.RawDetailedCategory)));

        // Amount range
        if (options.AmountMin is { } min)
            q = q.Where(t => Math.Abs(t.Amount) >= min);

        if (options.AmountMax is { } max)
            q = q.Where(t => Math.Abs(t.Amount) <= max);

        // Flow direction (Inflow/Outflow)
        if (options.Type is { } type)
            q = type.Equals("Inflow", StringComparison.OrdinalIgnoreCase)
                ? q.Where(t => t.Amount < 0)
                : q.Where(t => t.Amount > 0);

        // Pending status
        if (options.Pending is { } pend)
            q = q.Where(t => t.Pending == pend);

        // Payment channels
        if (options.Channels.Count > 0)
            q = q.Where(t => t.PaymentChannel != null && options.Channels.Contains(t.PaymentChannel));

        return q;
    }
}
