using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Services.Transactions;

public class TransactionService(AppDbContext db)
{
    /// <summary>
    /// Returns a page of transactions with optional search, sort, and account filter.
    /// Defaults to newest-first when no sort column is specified.
    /// </summary>
    public Task<List<Transaction>> GetPageAsync(
        int skip,
        int take,
        string? searchQuery = null,
        string? sortColumn = null,
        bool sortDescending = false,
        string? accountId = null)
    {
        var query = BuildQuery(searchQuery, accountId);
        query = ApplySort(query, sortColumn, sortDescending);
        return query.Skip(skip).Take(take).ToListAsync();
    }

    /// <summary>
    /// Returns the total transaction count for the current search and account filter.
    /// </summary>
    public Task<int> GetCountAsync(string? searchQuery = null, string? accountId = null)
    {
        return BuildQuery(searchQuery, accountId).CountAsync();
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
    /// Returns all transactions for a specific account, ordered date/id ascending.
    /// Used by TransactionOrchestrator for series and aggregate computation.
    /// </summary>
    public Task<List<Transaction>> GetForAccountAsync(string accountId)
    {
        return db.Transactions.AsNoTracking()
            .Where(t => t.SubDescription == accountId)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Returns transactions for a date range (inclusive), optionally filtered by account.
    /// Ordered newest-first for budget/reporting views.
    /// </summary>
    public Task<List<Transaction>> GetForDateRangeAsync(DateOnly from, DateOnly to, string? accountId = null)
    {
        var query = db.Transactions.AsNoTracking()
            .Where(t => DateOnly.FromDateTime(t.Date) >= from && DateOnly.FromDateTime(t.Date) <= to);

        if (!string.IsNullOrWhiteSpace(accountId))
            query = query.Where(t => t.SubDescription == accountId);

        return query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Returns total spending and income for the given account (or all accounts if null).
    /// </summary>
    public async Task<(decimal TotalSpending, decimal TotalIncome)> GetTotalsAsync(
        string? accountId = null,
        DateOnly? from = null,
        DateOnly? to = null)
    {
        var baseQuery = db.Transactions.AsQueryable();
        if (accountId is not null)
            baseQuery = baseQuery.Where(t => t.SubDescription == accountId);
        if (from is not null)
            baseQuery = baseQuery.Where(t => DateOnly.FromDateTime(t.Date) >= from);
        if (to is not null)
            baseQuery = baseQuery.Where(t => DateOnly.FromDateTime(t.Date) <= to);

        var spending = await baseQuery
            .Where(t => t.Type == "Debit" || t.Type == "debit")
            .SumAsync(t => (decimal?)(t.Amount < 0 ? -t.Amount : t.Amount)) ?? 0m;

        var income = await baseQuery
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

    /// <summary>
    /// Updates an existing transaction with new values.
    /// </summary>
    public async Task UpdateAsync(Transaction updated)
    {
        var existing = await db.Transactions.FindAsync(updated.Id);
        if (existing is null) return;
        existing.Date        = updated.Date;
        existing.Description = updated.Description;
        existing.Merchant    = updated.Merchant;
        existing.Category    = updated.Category;
        existing.DetailedCategory = updated.DetailedCategory;
        existing.ConfidenceLevel = updated.ConfidenceLevel;
        existing.Type        = updated.Type;
        existing.Amount      = updated.Amount;
        existing.Balance     = updated.Balance;
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Deletes a transaction by ID.
    /// </summary>
    public async Task DeleteAsync(int id)
    {
        var t = await db.Transactions.FindAsync(id);
        if (t is null) return;
        db.Transactions.Remove(t);
        await db.SaveChangesAsync();
    }

    private IQueryable<Transaction> BuildQuery(string? searchQuery, string? accountId = null)
    {
        var query = db.Transactions.AsNoTracking();

        if (accountId is not null)
            query = query.Where(t => t.SubDescription == accountId);

        if (string.IsNullOrWhiteSpace(searchQuery))
            return query;

        var pattern = $"%{searchQuery.Trim()}%";

        return query.Where(t =>
            EF.Functions.Like(t.Description, pattern) ||
            EF.Functions.Like(t.SubDescription, pattern) ||
            (t.Merchant != null && EF.Functions.Like(t.Merchant, pattern)) ||
            (t.Category != null && EF.Functions.Like(t.Category, pattern)) ||
            (t.DetailedCategory != null && EF.Functions.Like(t.DetailedCategory, pattern)) ||
            (t.RawDetailedCategory != null && EF.Functions.Like(t.RawDetailedCategory, pattern)));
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
            "Subcategory" => descending ? query.OrderByDescending(t => t.DetailedCategory ?? t.RawDetailedCategory)
                                        : query.OrderBy(t => t.DetailedCategory ?? t.RawDetailedCategory),
            "Confidence" => descending ? query.OrderByDescending(t => t.ConfidenceLevel)
                                        : query.OrderBy(t => t.ConfidenceLevel),
            _             => query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id),
        };
    }
}




