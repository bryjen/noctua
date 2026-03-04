using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Services;

public class TransactionService(AppDbContext db)
{
    /// <summary>
    /// Returns a page of transactions with optional search and sort.
    /// Defaults to newest-first when no sort column is specified.
    /// </summary>
    public Task<List<Transaction>> GetPageAsync(
        int skip,
        int take,
        string? searchQuery = null,
        string? sortColumn = null,
        bool sortDescending = false)
    {
        var query = BuildQuery(searchQuery);
        query = ApplySort(query, sortColumn, sortDescending);
        return query.Skip(skip).Take(take).ToListAsync();
    }

    /// <summary>
    /// Returns the total transaction count for the current search filter.
    /// </summary>
    public Task<int> GetCountAsync(string? searchQuery = null)
    {
        return BuildQuery(searchQuery).CountAsync();
    }

    /// <summary>
    /// Returns all transactions ordered newest-first, for use in the balance chart.
    /// </summary>
    public Task<List<Transaction>> GetAllOrderedAsync()
    {
        return db.Transactions.AsNoTracking()
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Returns total spending and income across all transactions this month.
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

        var pattern = $"%{searchQuery.Trim()}%";

        return query.Where(t =>
            EF.Functions.Like(t.Description, pattern) ||
            EF.Functions.Like(t.SubDescription, pattern) ||
            (t.Merchant != null && EF.Functions.Like(t.Merchant, pattern)) ||
            (t.Category != null && EF.Functions.Like(t.Category, pattern)));
    }

    private static IQueryable<Transaction> ApplySort(IQueryable<Transaction> query, string? sortColumn, bool descending)
    {
        return sortColumn switch
        {
            "Date"        => descending ? query.OrderBy(t => t.Date).ThenBy(t => t.Id)
                                        : query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id),
            "Description" => descending ? query.OrderByDescending(t => t.Description)
                                        : query.OrderBy(t => t.Description),
            "Amount"      => descending ? query.OrderByDescending(t => t.Amount)
                                        : query.OrderBy(t => t.Amount),
            "Balance"     => descending ? query.OrderByDescending(t => t.Balance)
                                        : query.OrderBy(t => t.Balance),
            "Account"     => descending ? query.OrderByDescending(t => t.SubDescription)
                                        : query.OrderBy(t => t.SubDescription),
            _             => query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id),
        };
    }
}
