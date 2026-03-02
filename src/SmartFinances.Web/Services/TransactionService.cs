using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Services;

public class TransactionService(AppDbContext db)
{
    /// <summary>
    /// Returns a page of transactions ordered from most recent to oldest.
    /// </summary>
    public Task<List<Transaction>> GetPageAsync(int skip, int take, string? searchQuery = null)
    {
        var query = BuildQuery(searchQuery);

        return query
            .OrderByDescending(t => t.Date)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    /// <summary>
    /// Returns the total transaction count for the current search filter.
    /// </summary>
    public Task<int> GetCountAsync(string? searchQuery = null)
    {
        return BuildQuery(searchQuery).CountAsync();
    }

    /// <summary>
    /// Returns total spending and income across all transactions.
    /// </summary>
    public async Task<(decimal TotalSpending, decimal TotalIncome)> GetTotalsAsync()
    {
        var spending = await db.Transactions
            .Where(t => t.Type == "Debit" || t.Type == "debit")
            .SumAsync(t => (decimal?)(t.Amount < 0 ? -t.Amount : t.Amount)) ?? 0m;

        var income = await db.Transactions
            .Where(t => t.Type == "Credit" || t.Type == "credit")
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        return (spending, income);
    }

    /// <summary>
    /// Adds one transaction and persists it immediately.
    /// </summary>
    public async Task AddAsync(Transaction transaction)
    {
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();
    }

    private IQueryable<Transaction> BuildQuery(string? searchQuery)
    {
        var query = db.Transactions.AsNoTracking();

        if (string.IsNullOrWhiteSpace(searchQuery))
            return query;

        var term = searchQuery.Trim();
        var pattern = $"%{term}%";

        return query.Where(t =>
            EF.Functions.Like(t.Description, pattern) ||
            EF.Functions.Like(t.SubDescription, pattern));
    }
}
