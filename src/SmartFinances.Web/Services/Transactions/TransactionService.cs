using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Services.Transactions;

public class TransactionService(IDbContextFactory<AppDbContext> dbFactory)
{
    /// <summary>
    /// Returns a page of transactions with optional search, sort, and account filter.
    /// Defaults to newest-first when no sort column is specified.
    /// </summary>
    public async Task<List<Transaction>> GetPageAsync(
        Guid userId,
        int skip,
        int take,
        string? searchQuery = null,
        string? sortColumn = null,
        bool sortDescending = false,
        string? accountId = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = BuildQuery(db, userId, searchQuery, accountId, from, to);
        query = ApplySort(query, sortColumn, sortDescending);
        return await query.Skip(skip).Take(take).ToListAsync(ct);
    }

    /// <summary>
    /// Returns the total transaction count for the current search, account, and date filters.
    /// </summary>
    public async Task<int> GetCountAsync(
        Guid userId, 
        string? searchQuery = null, 
        string? accountId = null, 
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await BuildQuery(db, userId, searchQuery, accountId, from, to).CountAsync(ct);
    }

    /// <summary>
    /// Returns all transactions ordered newest-first, for use in the balance chart.
    /// </summary>
    public async Task<List<Transaction>> GetAllOrderedAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await BuildQuery(db, userId, null, null)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Returns all transactions for a specific account, ordered date/id ascending.
    /// Used by TransactionOrchestrator for series and aggregate computation.
    /// </summary>
    public async Task<List<Transaction>> GetForAccountAsync(Guid userId, string accountId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await BuildQuery(db, userId, null, accountId)
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Id)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Returns transactions for a date range (inclusive), optionally filtered by account.
    /// Ordered newest-first for budget/reporting views.
    /// </summary>
    public async Task<List<Transaction>> GetForDateRangeAsync(Guid userId, DateOnly from, DateOnly to, string? accountId = null, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var query = BuildQuery(db, userId, null, accountId)
            .Where(t => DateOnly.FromDateTime(t.Date) >= from && DateOnly.FromDateTime(t.Date) <= to);

        return await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Returns total spending and income for the given account (or all accounts if null).
    /// </summary>
    public async Task<(decimal TotalSpending, decimal TotalIncome)> GetTotalsAsync(
        Guid userId,
        string? accountId = null,
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var baseQuery = BuildQuery(db, userId, null, accountId);
        
        if (from is not null)
            baseQuery = baseQuery.Where(t => DateOnly.FromDateTime(t.Date) >= from);
        if (to is not null)
            baseQuery = baseQuery.Where(t => DateOnly.FromDateTime(t.Date) <= to);

        var spending = await baseQuery
            .Where(t => t.Amount > 0)
            .SumAsync(t => (decimal?)t.Amount, ct) ?? 0m;

        var income = await baseQuery
            .Where(t => t.Amount < 0)
            .SumAsync(t => (decimal?)-t.Amount, ct) ?? 0m;

        return (spending, income);
    }

    /// <summary>
    /// Adds one transaction and persists it immediately.
    /// </summary>
    public async Task AddAsync(Transaction transaction, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Updates an existing transaction with new values.
    /// </summary>
    public async Task UpdateAsync(Transaction updated, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var existing = await db.Transactions.FindAsync([updated.Id], ct);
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
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Deletes a transaction by ID.
    /// </summary>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var t = await db.Transactions.FindAsync([id], ct);
        if (t is null) return;
        db.Transactions.Remove(t);
        await db.SaveChangesAsync(ct);
    }

    private IQueryable<Transaction> BuildQuery(
        AppDbContext db, 
        Guid userId, 
        string? searchQuery, 
        string? accountId = null,
        DateOnly? from = null,
        DateOnly? to = null)
    {
        var query = db.Transactions.AsNoTracking()
            .Join(db.PlaidAccounts, 
                t => t.SubDescription, 
                a => a.PlaidAccountId, 
                (t, a) => new { Transaction = t, Account = a })
            .Join(db.PlaidItems,
                x => x.Account.PlaidItemFk,
                i => i.Id,
                (x, i) => new { x.Transaction, x.Account, Item = i })
            .Where(x => x.Item.UserId == userId);

        if (accountId is not null)
            query = query.Where(x => x.Transaction.SubDescription == accountId);

        if (from is not null)
            query = query.Where(x => DateOnly.FromDateTime(x.Transaction.Date) >= from.Value);
        if (to is not null)
            query = query.Where(x => DateOnly.FromDateTime(x.Transaction.Date) <= to.Value);

        var resultQuery = query.Select(x => x.Transaction);

        if (string.IsNullOrWhiteSpace(searchQuery))
            return resultQuery;

        var pattern = $"%{searchQuery.Trim()}%";

        return resultQuery.Where(t =>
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
