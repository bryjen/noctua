using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Executes Plaid transaction-sync workflows and writes sync outcomes to local persistence.
/// Owns cursor paging, transaction upserts, sync-history rows, and post-sync account balance refresh.
/// </summary>
public sealed class PlaidTransactionSyncService(
    PlaidClient plaidClient,
    AppDbContext db,
    PlaidTransactionMapper mapper,
    IOptions<PlaidSyncOptions> plaidSyncOptions)
{
    /// <summary>
    /// Syncs transactions for all linked Plaid items for the user.
    /// maxPages exists for manual throttling; webhook sync should use completion methods.
    /// </summary>
    public async Task<PlaidSyncInfo> SyncTransactionsAsync(Guid userId, int maxPages = 5, CancellationToken ct = default)
    {
        var items = await db.PlaidItems
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

        if (items.Count == 0)
        {
            return new PlaidSyncInfo(null, DateTimeOffset.UtcNow, null, null, 0, 0, 0, 0, 0);
        }

        var totalAdded = 0;
        var totalModified = 0;
        var totalRemoved = 0;
        var totalFetched = 0;
        var totalPages = 0;
        var allDates = new List<DateOnly>();
        PlaidSyncInfo? lastSyncInfo = null;

        foreach (var item in items)
        {
            var itemResult = await SyncItemAsync(item, maxPages, ct);
            lastSyncInfo = itemResult;
            totalAdded += itemResult.Added;
            totalModified += itemResult.Modified;
            totalRemoved += itemResult.Removed;
            totalFetched += itemResult.TotalFetched;
            totalPages += itemResult.PagesFetched;

            if (itemResult.FetchRangeStart.HasValue)
            {
                allDates.Add(itemResult.FetchRangeStart.Value);
            }

            if (itemResult.FetchRangeEnd.HasValue)
            {
                allDates.Add(itemResult.FetchRangeEnd.Value);
            }
        }

        var globalStart = allDates.Count > 0 ? allDates.Min() : (DateOnly?)null;
        var globalEnd = allDates.Count > 0 ? allDates.Max() : (DateOnly?)null;

        return lastSyncInfo is null
            ? new PlaidSyncInfo(null, DateTimeOffset.UtcNow, globalStart, globalEnd, totalAdded, totalModified, totalRemoved, totalFetched, totalPages)
            : new PlaidSyncInfo(lastSyncInfo.InstitutionName, lastSyncInfo.LastSyncedAt, globalStart, globalEnd, totalAdded, totalModified, totalRemoved, totalFetched, totalPages);
    }

    /// <summary>
    /// Syncs one item to completion (has_more == false) for webhook-driven updates.
    /// </summary>
    public async Task<PlaidSyncInfo?> SyncItemByPlaidItemIdAsync(string plaidItemId, CancellationToken ct = default)
    {
        var item = await db.PlaidItems
            .FirstOrDefaultAsync(i => i.PlaidItemId == plaidItemId, ct);

        if (item is null)
        {
            return null;
        }

        return await SyncItemAsync(item, maxPages: null, ct);
    }

    /// <summary>
    /// Persists webhook update flags for an item.
    /// </summary>
    public async Task UpdateWebhookStatusAsync(
        string plaidItemId,
        bool? initialUpdateComplete,
        bool? historicalUpdateComplete,
        CancellationToken ct = default)
    {
        var item = await db.PlaidItems.FirstOrDefaultAsync(i => i.PlaidItemId == plaidItemId, ct);
        if (item is null)
        {
            return;
        }

        item.LastWebhookReceivedAt = DateTimeOffset.UtcNow;
        if (initialUpdateComplete.HasValue)
        {
            item.InitialUpdateComplete = initialUpdateComplete.Value;
        }

        if (historicalUpdateComplete.HasValue)
        {
            item.HistoricalUpdateComplete = historicalUpdateComplete.Value;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Returns the most recent persisted sync summary for a user, if any.
    /// </summary>
    public async Task<PlaidSyncInfo?> GetLastSyncInfoAsync(Guid userId, CancellationToken ct = default)
    {
        var result = await db.PlaidSyncRecords
            .Where(r => db.PlaidItems.Any(i => i.Id == r.PlaidItemFk && i.UserId == userId))
            .OrderByDescending(r => r.SyncedAt)
            .Join(db.PlaidItems, r => r.PlaidItemFk, i => i.Id,
                (r, i) => new { r, i.InstitutionName })
            .Select(x => new PlaidSyncInfo(
                x.InstitutionName,
                x.r.SyncedAt,
                x.r.FetchRangeStart,
                x.r.FetchRangeEnd,
                x.r.Added,
                x.r.Modified,
                x.r.Removed,
                x.r.TotalFetched,
                x.r.PagesFetched))
            .FirstOrDefaultAsync(ct);

        return result;
    }

    private async Task<PlaidSyncInfo> SyncItemAsync(PlaidItem item, int? maxPages, CancellationToken ct)
    {
        var syncWindow = await FetchSyncWindowAsync(item.AccessToken, item.Cursor, maxPages, ct);

        var added = await ApplyAddedAsync(syncWindow.Added, ct);
        var modified = await ApplyModifiedAsync(syncWindow.Modified, ct);
        var removed = await ApplyRemovedAsync(syncWindow.RemovedTransactionIds, ct);

        var changedDates = syncWindow.Added
            .Concat(syncWindow.Modified)
            .Where(w => w.Date != DateOnly.MinValue)
            .Select(w => w.Date)
            .ToList();

        var fetchStart = changedDates.Count > 0 ? changedDates.Min() : (DateOnly?)null;
        var fetchEnd = changedDates.Count > 0 ? changedDates.Max() : (DateOnly?)null;
        var now = DateTimeOffset.UtcNow;

        db.PlaidSyncRecords.Add(new PlaidSyncRecord
        {
            PlaidItemFk = item.Id,
            SyncedAt = now,
            FetchRangeStart = fetchStart,
            FetchRangeEnd = fetchEnd,
            Added = added,
            Modified = modified,
            Removed = removed,
            TotalFetched = syncWindow.TotalFetched,
            PagesFetched = syncWindow.PagesFetched
        });

        item.Cursor = syncWindow.NextCursor;
        await db.SaveChangesAsync(ct);

        await RefreshAccountsAndBalancesAsync(item.AccessToken, ct);

        return new PlaidSyncInfo(
            item.InstitutionName,
            now,
            fetchStart,
            fetchEnd,
            added,
            modified,
            removed,
            syncWindow.TotalFetched,
            syncWindow.PagesFetched);
    }

    private async Task<SyncWindow> FetchSyncWindowAsync(string accessToken, string? startingCursor, int? maxPages, CancellationToken ct)
    {
        var originalCursor = startingCursor;
        var retryLimit = Math.Max(0, plaidSyncOptions.Value.MutationRetryLimit);

        for (var attempt = 0; attempt <= retryLimit; attempt++)
        {
            var cursor = originalCursor;
            var hasMore = true;
            var pageCount = 0;
            var mutationDuringPagination = false;
            var added = new List<PlaidTransactionWriteModel>();
            var modified = new List<PlaidTransactionWriteModel>();
            var removed = new List<string>();

            while (hasMore)
            {
                ct.ThrowIfCancellationRequested();

                if (maxPages.HasValue && pageCount >= maxPages.Value)
                {
                    break;
                }

                var sync = await plaidClient.TransactionsSyncAsync(
                    new TransactionsSyncRequest
                    {
                        AccessToken = accessToken,
                        Cursor = cursor,
                        Count = 100
                    });

                var errorCode = sync.Error?.ErrorCode;
                if (!sync.IsSuccessStatusCode || sync.Error is not null)
                {
                    var isMutationDuringPagination =
                        string.Equals(errorCode, "TRANSACTIONS_SYNC_MUTATION_DURING_PAGINATION", StringComparison.Ordinal)
                        && pageCount > 0;

                    if (isMutationDuringPagination)
                    {
                        mutationDuringPagination = true;
                        break;
                    }

                    var message = sync.Error?.ErrorMessage ?? "Unknown Plaid sync error.";
                    throw new InvalidOperationException($"Plaid transactions/sync failed [{errorCode ?? "unknown_error"}]: {message}");
                }

                pageCount++;
                added.AddRange(sync.Added.Select(mapper.MapTransaction));
                modified.AddRange(sync.Modified.Select(mapper.MapTransaction));
                removed.AddRange(sync.Removed.Select(r => r.TransactionId));

                cursor = sync.NextCursor;
                hasMore = sync.HasMore;
            }

            if (mutationDuringPagination)
            {
                if (attempt < retryLimit)
                {
                    continue;
                }

                throw new InvalidOperationException("Plaid sync failed repeatedly due pagination mutations. Retry later.");
            }

            return new SyncWindow(
                cursor,
                pageCount,
                added,
                modified,
                removed);
        }

        throw new InvalidOperationException("Plaid sync exhausted retries unexpectedly.");
    }

    private async Task<int> ApplyAddedAsync(List<PlaidTransactionWriteModel> writeModels, CancellationToken ct)
    {
        if (writeModels.Count == 0)
        {
            return 0;
        }

        var ids = writeModels.Select(w => w.TransactionId).ToHashSet();
        var existingIds = await db.Transactions
            .Where(t => t.Filter != null && ids.Contains(t.Filter))
            .Select(t => t.Filter!)
            .ToHashSetAsync(ct);

        var toInsert = writeModels
            .Where(w => !existingIds.Contains(w.TransactionId))
            .Select(CreateTransactionEntity)
            .ToList();

        if (toInsert.Count > 0)
        {
            db.Transactions.AddRange(toInsert);
            await db.SaveChangesAsync(ct);
        }

        return toInsert.Count;
    }

    private async Task<int> ApplyModifiedAsync(List<PlaidTransactionWriteModel> writeModels, CancellationToken ct)
    {
        if (writeModels.Count == 0)
        {
            return 0;
        }

        var ids = writeModels.Select(w => w.TransactionId).ToHashSet();
        var existing = await db.Transactions
            .Where(t => t.Filter != null && ids.Contains(t.Filter))
            .ToListAsync(ct);

        var existingById = existing
            .Where(t => t.Filter is not null)
            .ToDictionary(t => t.Filter!, t => t);

        var updatedCount = 0;
        var inserts = new List<Transaction>();

        foreach (var writeModel in writeModels)
        {
            if (existingById.TryGetValue(writeModel.TransactionId, out var entity))
            {
                ApplyWriteModel(entity, writeModel);
                updatedCount++;
            }
            else
            {
                inserts.Add(CreateTransactionEntity(writeModel));
            }
        }

        if (inserts.Count > 0)
        {
            db.Transactions.AddRange(inserts);
        }

        if (updatedCount > 0 || inserts.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }

        return updatedCount + inserts.Count;
    }

    private async Task<int> ApplyRemovedAsync(List<string> removedTransactionIds, CancellationToken ct)
    {
        if (removedTransactionIds.Count == 0)
        {
            return 0;
        }

        var toDelete = await db.Transactions
            .Where(t => t.Filter != null && removedTransactionIds.Contains(t.Filter))
            .ToListAsync(ct);

        if (toDelete.Count == 0)
        {
            return 0;
        }

        db.Transactions.RemoveRange(toDelete);
        await db.SaveChangesAsync(ct);
        return toDelete.Count;
    }

    private async Task RefreshAccountsAndBalancesAsync(string accessToken, CancellationToken ct)
    {
        var freshAccountsResponse = await plaidClient.AccountsGetAsync(
            new AccountsGetRequest { AccessToken = accessToken });
        var freshAccounts = freshAccountsResponse.Accounts;

        foreach (var account in freshAccounts)
        {
            await db.PlaidAccounts
                .Where(a => a.PlaidAccountId == account.AccountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.CurrentBalance, account.Balances.Current)
                    .SetProperty(a => a.AvailableBalance, account.Balances.Available), ct);
        }

        foreach (var account in freshAccounts)
        {
            if (!account.Balances.Current.HasValue)
            {
                continue;
            }

            var txRows = await db.Transactions
                .Where(t => t.SubDescription == account.AccountId)
                .OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
                .ToListAsync(ct);

            var runningBalance = account.Balances.Current.Value;
            foreach (var tx in txRows)
            {
                tx.Balance = runningBalance;
                if (tx.Type == "Debit")
                {
                    runningBalance += tx.Amount;
                }
                else
                {
                    runningBalance -= tx.Amount;
                }
            }

            await db.SaveChangesAsync(ct);
        }
    }

    private static Transaction CreateTransactionEntity(PlaidTransactionWriteModel writeModel)
    {
        var entity = new Transaction
        {
            Filter = writeModel.TransactionId,
            Balance = 0m
        };

        ApplyWriteModel(entity, writeModel);
        return entity;
    }

    private static void ApplyWriteModel(Transaction transaction, PlaidTransactionWriteModel writeModel)
    {
        transaction.Date = writeModel.DateTime;
        transaction.Description = writeModel.Description;
        transaction.SubDescription = writeModel.AccountId;
        transaction.Merchant = writeModel.Merchant;
        transaction.Category = writeModel.Category;
        transaction.PlaidPrimaryCategory = ParsePrimaryCategory(writeModel.PlaidPrimaryCategory);
        transaction.Type = writeModel.Type;
        transaction.Amount = writeModel.Amount;
        transaction.Pending = writeModel.Pending == 1;
        transaction.AuthorizedDate = writeModel.AuthorizedDate is not null ? DateOnly.Parse(writeModel.AuthorizedDate) : null;
        transaction.PaymentChannel = writeModel.PaymentChannel;
        transaction.Currency = writeModel.Currency;
        transaction.DetailedCategory = writeModel.DetailedCategory;
        transaction.PlaidDetailedCategory = ParseDetailedCategory(writeModel.PlaidDetailedCategory);
        transaction.RawPrimaryCategory = writeModel.RawPrimaryCategory;
        transaction.RawDetailedCategory = writeModel.RawDetailedCategory;
        transaction.ConfidenceLevel = writeModel.ConfidenceLevel;
        transaction.LogoUrl = writeModel.LogoUrl;
        transaction.Website = writeModel.Website;
        transaction.NameClean = writeModel.Name;
    }

    private static PlaidPrimaryCategory ParsePrimaryCategory(string value)
    {
        return Enum.TryParse<PlaidPrimaryCategory>(value, ignoreCase: true, out var parsed)
            ? parsed
            : PlaidPrimaryCategory.Unknown;
    }

    private static PlaidDetailedCategory ParseDetailedCategory(string value)
    {
        return Enum.TryParse<PlaidDetailedCategory>(value, ignoreCase: true, out var parsed)
            ? parsed
            : PlaidDetailedCategory.Unknown;
    }

    private sealed record SyncWindow(
        string? NextCursor,
        int PagesFetched,
        List<PlaidTransactionWriteModel> Added,
        List<PlaidTransactionWriteModel> Modified,
        List<string> RemovedTransactionIds)
    {
        public int TotalFetched => Added.Count + Modified.Count + RemovedTransactionIds.Count;
    }
}

