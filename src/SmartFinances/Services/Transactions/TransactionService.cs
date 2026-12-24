using System.Data;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Data;
using SmartFinances.Models;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Services.Transactions;

public class TransactionService(IDbContextFactory<AppDbContext> dbFactory)
{
#region Public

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
        existing.PlaidCategory = updated.PlaidCategory;
        existing.Type        = updated.Type;
        existing.Amount      = updated.Amount;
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

    /// <summary>
    /// Atomically applies a sync delta (added/modified/removed transactions) for a user.
    /// Consolidates all database changes into a single transaction with ReadCommitted isolation.
    /// Returns counts of operations performed.
    /// </summary>
    /// <param name="userId">The user ID for ownership verification.</param>
    /// <param name="addedTransactions">Transactions to be added from the remote sync.</param>
    /// <param name="modifiedTransactions">Transactions to be modified from the remote sync.</param>
    /// <param name="removedPlaidTransactionIds">Plaid transaction IDs to be removed/deleted.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A TransactionSyncResult with counts of added, modified, and deleted transactions.</returns>
    /// <exception cref="InvalidOperationException">Thrown if user has no existing transactions and the added list is empty.</exception>
    public async Task<(int Added, int Modified, int Deleted)> ApplySyncDeltaAsync(
        Guid userId,
        List<Transaction> addedTransactions,
        List<Transaction> modifiedTransactions,
        List<string> removedPlaidTransactionIds,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        
        // Validate user ownership (optional paranoia check)
        var userHasTransactions = await db.Transactions
            .AsNoTracking()
            .Join(db.PlaidAccounts, t => t.PlaidAccountId, a => a.PlaidAccountId,
                (t, a) => new { Transaction = t, Account = a })
            .Join(db.PlaidItems, x => x.Account.PlaidItemFk, i => i.Id,
                (x, i) => new { x.Transaction, Item = i })
            .AnyAsync(x => x.Item.UserId == userId, ct);
        
        if (!userHasTransactions && addedTransactions.Count == 0)
            throw new InvalidOperationException($"User {userId} has no transactions or accounts linked.");

        // Get local state for deduplication
        var localTransactions = await db.Transactions
            .Where(t => addedTransactions.Select(a => a.PlaidAccountId).Contains(t.PlaidAccountId))
            .ToListAsync(ct);

        // Compute delta (deduplication + conflict detection)
        var delta = ComputeChanges(addedTransactions, modifiedTransactions, removedPlaidTransactionIds, localTransactions);

        // Single atomic transaction
        using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct))
        {
            try
            {
                // Apply all changes
                if (delta.ToAdd.Count > 0)
                    db.Transactions.AddRange(delta.ToAdd);
                
                if (delta.ToModify.Count > 0)
                    db.Transactions.UpdateRange(delta.ToModify);
                
                if (delta.ToDelete.Count > 0)
                    db.Transactions.RemoveRange(delta.ToDelete);

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return (
                    Added: delta.ToAdd.Count,
                    Modified: delta.ToModify.Count,
                    Deleted: delta.ToDelete.Count);
            }
            catch
            {
                await tx.RollbackAsync(ct);
                throw;
            }
        }
    }

    /// <summary>
    /// Returns transactions by their Plaid transaction IDs, verifying user ownership.
    /// Used when loading transactions related to a recurring stream.
    /// </summary>
    public async Task<List<Transaction>> GetByPlaidTransactionIdsAsync(
        Guid userId,
        List<string> plaidTransactionIds,
        CancellationToken ct = default)
    {
        if (plaidTransactionIds.Count == 0)
            return [];

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var transactions = await db.Transactions
            .AsNoTracking()
            .Join(db.PlaidAccounts,
                t => t.PlaidAccountId,
                a => a.PlaidAccountId,
                (t, a) => new { Transaction = t, Account = a })
            .Join(db.PlaidItems,
                x => x.Account.PlaidItemFk,
                i => i.Id,
                (x, i) => new { x.Transaction, Item = i })
            .Where(x => x.Item.UserId == userId &&
                        x.Transaction.PlaidTransactionId != null &&
                        plaidTransactionIds.Contains(x.Transaction.PlaidTransactionId))
            .Select(x => x.Transaction)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToListAsync(ct);

        return transactions;
    }

    // TODO: make this scopable
    public async Task<(int DuplicatePlaidIds, int RemovedRows)> DedupTransactionsAsync(
        Guid userId,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        IQueryable<Transaction> ForUserPlaidKeyed()
        {
            return
                from t in db.Transactions
                join a in db.PlaidAccounts on t.PlaidAccountId equals a.PlaidAccountId
                join i in db.PlaidItems on a.PlaidItemFk equals i.Id
                where i.UserId == userId
                      && t.PlaidTransactionId != null
                      && t.PlaidTransactionId != ""
                select t;
        }

        var duplicatePlaidIds = await ForUserPlaidKeyed()
            .GroupBy(t => t.PlaidTransactionId!)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToListAsync(ct);

        if (duplicatePlaidIds.Count == 0)
            return (0, 0);

        var idsToDelete = new List<Guid>();

        foreach (var plaidId in duplicatePlaidIds)
        {
            var rowIds = await ForUserPlaidKeyed()
                .Where(t => t.PlaidTransactionId == plaidId)
                .OrderByDescending(t => t.Id)           // survivor: first; delete the rest
                .Select(t => t.Id)
                .ToListAsync(ct);

            idsToDelete.AddRange(rowIds.Skip(1));
        }

        if (idsToDelete.Count == 0)
            return (duplicatePlaidIds.Count, 0);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var removed = await db.Transactions
                .Where(t => idsToDelete.Contains(t.Id))
                .ExecuteDeleteAsync(ct);

            await tx.CommitAsync(ct);
            return (duplicatePlaidIds.Count, removed);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
    
    #endregion

    // Joins Transactions → PlaidAccounts → PlaidItems to scope results to the user,
    // then applies optional account, date range, and full-text search filters.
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
                t => t.PlaidAccountId, 
                a => a.PlaidAccountId, 
                (t, a) => new { Transaction = t, Account = a })
            .Join(db.PlaidItems,
                x => x.Account.PlaidItemFk,
                i => i.Id,
                (x, i) => new { x.Transaction, x.Account, Item = i })
            .Where(x => x.Item.UserId == userId);

        if (accountId is not null)
            query = query.Where(x => x.Transaction.PlaidAccountId == accountId);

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
            EF.Functions.Like(t.PlaidAccountId, pattern) ||
            (t.Merchant != null && EF.Functions.Like(t.Merchant.Name, pattern)) ||
            (t.Category != null && EF.Functions.Like(t.Category, pattern)) ||
            (t.DetailedCategory != null && EF.Functions.Like(t.DetailedCategory, pattern)) ||
            (t.RawDetailedCategory != null && EF.Functions.Like(t.RawDetailedCategory, pattern)));
    }

    // Applies ordering based on the requested sort column; defaults to newest-first if column is unrecognized or null.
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
            "Account"     => descending ? query.OrderByDescending(t => t.PlaidAccountId)
                                         : query.OrderBy(t => t.PlaidAccountId),
            "Subcategory" => descending ? query.OrderByDescending(t => t.DetailedCategory ?? t.RawDetailedCategory)
                                         : query.OrderBy(t => t.DetailedCategory ?? t.RawDetailedCategory),
            "Confidence" => descending ? query.OrderByDescending(t => t.PlaidCategory.Confidence)
                                         : query.OrderBy(t => t.PlaidCategory.Confidence),
            _             => query.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id),
        };
    }

    /// <summary>
    /// Computes the delta of changes between remote and local transactions.
    /// Deduplicates additions, filters modifications to local-only, and filters deletions by the removed list.
    /// </summary>
    /// <param name="added">Remote transactions to be added.</param>
    /// <param name="modified">Remote transactions to be modified.</param>
    /// <param name="removedIds">IDs of transactions to be deleted.</param>
    /// <param name="localTransactions">Current local transactions for deduplication and validation.</param>
    /// <returns>A SyncDelta containing filtered additions, modifications, and deletions.</returns>
    private static (List<Transaction> ToAdd, List<Transaction> ToModify, List<Transaction> ToDelete) 
        ComputeChanges(
            List<Transaction> added,
            List<Transaction> modified,
            List<string> removedIds,
            List<Transaction> localTransactions)
    {
        var localById = localTransactions.ToDictionary(t => t.PlaidTransactionId ?? string.Empty);

        var toAdd = added
            .Where(t => !localById.ContainsKey(t.PlaidTransactionId ?? string.Empty))
            .ToList();

        var toModify = modified
            .Where(t => localById.ContainsKey(t.PlaidTransactionId ?? string.Empty))
            .ToList();

        var toDelete = localTransactions
            .Where(t => removedIds.Contains(t.PlaidTransactionId ?? string.Empty))
            .ToList();

        // tuple reprs delta of trans to sync: additions, modifications, deletions
        // used internally by sync operations to track changes before persistence
        return (toAdd, toModify, toDelete);
    }

    /// <summary>
    /// Applies modifications from a remote (Plaid) transaction to a local stored transaction.
    /// Treats remote as the source of truth, copying all transaction field values except system-managed fields.
    /// This is a mutation operation: the local transaction object is modified in place and returned.
    /// </summary>
    /// <param name="local">The local transaction to be modified in place.</param>
    /// <param name="remote">The remote (Plaid) transaction serving as the source of truth.</param>
    /// <returns>The modified local transaction.</returns>
    private static Transaction ApplyModifications(Transaction local, Transaction remote)
    {
        local.Date = remote.Date;
        local.Description = remote.Description;
        local.Category = remote.Category;
        local.PlaidCategory = remote.PlaidCategory;
        local.Type = remote.Type;
        local.Amount = remote.Amount;
        local.Pending = remote.Pending;
        local.AuthorizedDate = remote.AuthorizedDate;
        local.PaymentChannel = remote.PaymentChannel;
        local.Currency = remote.Currency;
        local.DetailedCategory = remote.DetailedCategory;
        local.RawPrimaryCategory = remote.RawPrimaryCategory;
        local.RawDetailedCategory = remote.RawDetailedCategory;
        
        return local;
    }
}
