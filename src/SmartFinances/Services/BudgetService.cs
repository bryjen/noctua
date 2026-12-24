using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Transactions;

namespace SmartFinances.Services;

public class BudgetService(TransactionService transactionService)
{
    public sealed record BudgetMonthRange(int Month, int Year, DateOnly Start, DateOnly End);

    public sealed record CategorySpend(string Category, decimal Spent, int TransactionCount);

    public sealed record SubcategorySpend(string Subcategory, decimal Spent, int TransactionCount);

    public BudgetMonthRange GetMonthRange(int month, int year)
    {
        if (month is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");

        if (year is < 1900 or > 9999)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1900 and 9999.");

        var start = new DateOnly(year, month, 1);
        var end = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
        return new BudgetMonthRange(month, year, start, end);
    }

    public async Task<List<CategorySpend>> GetCategorySpendAsync(Guid userId, int month, int year, string? accountId = null, CancellationToken ct = default)
    {
        var range = GetMonthRange(month, year);
        var transactions = await transactionService.GetForDateRangeAsync(userId, range.Start, range.End, accountId, ct);

        return transactions
            .Where(IsBudgetDebit)
            .GroupBy(t => NormalizeCategory(t.Category))
            .Select(g => new CategorySpend(
                g.Key,
                g.Sum(GetSpendAmount),
                g.Count()))
            .OrderByDescending(x => x.Spent)
            .ThenBy(x => x.Category)
            .ToList();
    }

    public async Task<List<SubcategorySpend>> GetSubcategorySpendAsync(Guid userId, int month, int year, string category, string? accountId = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(category))
            throw new ArgumentException("Category is required.", nameof(category));

        var normalizedCategory = NormalizeCategory(category);
        var range = GetMonthRange(month, year);
        var transactions = await transactionService.GetForDateRangeAsync(userId, range.Start, range.End, accountId, ct);

        return transactions
            .Where(IsBudgetDebit)
            .Where(t => NormalizeCategory(t.Category) == normalizedCategory)
            .GroupBy(t => NormalizeSubcategory(t))
            .Select(g => new SubcategorySpend(
                g.Key,
                g.Sum(GetSpendAmount),
                g.Count()))
            .OrderByDescending(x => x.Spent)
            .ThenBy(x => x.Subcategory)
            .ToList();
    }

    private static bool IsBudgetDebit(Transaction t)
        => t.Amount > 0;

    private static decimal GetSpendAmount(Transaction t)
        => Math.Abs(t.Amount);

    private static string NormalizeCategory(string? category)
        => string.IsNullOrWhiteSpace(category) ? "Uncategorized" : category.Trim();

    private static string NormalizeSubcategory(Transaction transaction)
    {
        var subcategory = transaction.DetailedCategory ?? transaction.RawDetailedCategory;
        return string.IsNullOrWhiteSpace(subcategory) ? "Uncategorized" : subcategory.Trim();
    }
}
