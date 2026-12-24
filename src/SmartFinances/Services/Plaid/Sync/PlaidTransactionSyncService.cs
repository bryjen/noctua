using Going.Plaid;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Correlation;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.Transactions.Enrichment;

namespace SmartFinances.Services.Plaid.Sync;

/// <summary>
/// Summary of a Plaid sync execution stored and shown in SmartFinances.
/// </summary>
public sealed record PlaidSyncInfo(
    string? InstitutionName,
    DateTimeOffset? LastSyncedAt,
    DateOnly? FetchRangeStart,
    DateOnly? FetchRangeEnd,
    int Added,
    int Modified,
    int Removed,
    int TotalFetched,
    int BatchCount,
    string? Cursor = null,
    bool HasMore = false,
    string? Trigger = null,
    long? DurationMs = null,
    string? ErrorMessage = null)
{
    public static PlaidSyncInfo Default => new(null, DateTimeOffset.UtcNow, null, null, 0, 0, 0, 0, 0);

    public bool HasChanges => Added + Modified + Removed > 0;  // additive, (-ve) case impossible
};

/// <summary>
/// Executes Plaid transaction-sync workflows and writes sync outcomes to local persistence.
/// Owns cursor paging, transaction upserts, sync-history rows, and post-sync account balance refresh.
/// </summary>
public sealed class PlaidTransactionSyncService(
    PlaidClientFactory plaidClientFactory,
    IDbContextFactory<AppDbContext> dbFactory,
    PlaidTransactionMapper mapper,
    PlaidWebhookOptions plaidWebhookOptions,
    TransactionService transactionService,
    EnrichmentOrchestrator enrichmentOrchestrator,
    IOperationContext operationContext,
    ILogger<PlaidTransactionSyncService> logger)
{
    /// <summary>
    /// Syncs one item to completion (has_more == false) for webhook-driven updates.
    /// </summary>
    public async Task<PlaidSyncInfo?> SyncItemByPlaidItemIdAsync(string plaidItemId, CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("SyncItemByPlaidItemId");
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await db.PlaidItems
            .FirstOrDefaultAsync(i => i.PlaidItemId == plaidItemId, ct);

        if (item is null)
        {
            logger.LogWarning("Webhook sync requested for unknown plaid_item_id={PlaidItemId}", plaidItemId);
            return null;
        }

        logger.LogInformation("Starting webhook-driven sync for plaid_item_id={PlaidItemId} user_id={UserId}", plaidItemId, item.UserId);
        return await SyncItemAsync(item.Id, "Webhook", ct);
    }
    
    /// <summary>
    /// Syncs transactions for all linked Plaid items for the user.
    /// Syncs to completion (has_more == false) for each item.
    /// </summary>
    public async Task<PlaidSyncInfo> SyncTransactionsAsync(
        Guid userId, 
        string trigger = "Manual",  // effectively just metadata
        CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("SyncTransactions");
        logger.LogInformation("Starting transaction sync for user={UserId} trigger={Trigger}", userId, trigger);
        
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await db.PlaidItems
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

        if (items.Count == 0)
        {
            logger.LogInformation("No linked Plaid items found for user={UserId}", userId);
            return PlaidSyncInfo.Default;
        }

        logger.LogInformation("Found {ItemCount} Plaid item(s) to sync for user={UserId}", items.Count, userId);

        var totalAdded = 0;
        var totalModified = 0;
        var totalRemoved = 0;
        var totalFetched = 0;
        var totalBatches = 0;
        var allDates = new List<DateOnly>();
        PlaidSyncInfo? lastSyncInfo = null;

        foreach (var item in items)
        {
            var itemResult = await SyncItemAsync(item.Id, trigger, ct);
            lastSyncInfo = itemResult;
            totalAdded += itemResult.Added;
            totalModified += itemResult.Modified;
            totalRemoved += itemResult.Removed;
            totalFetched += itemResult.TotalFetched;
            totalBatches += itemResult.BatchCount;

            if (itemResult.FetchRangeStart.HasValue)
            {
                allDates.Add(itemResult.FetchRangeStart.Value);
            }

            if (itemResult.FetchRangeEnd.HasValue)
            {
                allDates.Add(itemResult.FetchRangeEnd.Value);
            }
        }

        {  // deduping
            var (duplicatePlaidIds, removedRows) = await transactionService.DedupTransactionsAsync(userId, ct);
            if (removedRows > 0)
            {
                logger.LogWarning(
                    "Post-sync dedup for user={UserId}: duplicate_plaid_id_groups={DuplicateGroups} rows_removed={RemovedRows}",
                    userId, duplicatePlaidIds, removedRows);
            }
            else if (duplicatePlaidIds > 0)
            {
                logger.LogWarning(
                    "Post-sync dedup found {DuplicateGroups} duplicate Plaid id groups but removed 0 rows for user={UserId}",
                    duplicatePlaidIds, userId);
            }
        }

        var globalStart = allDates.Count > 0 ? allDates.Min() : (DateOnly?)null;
        var globalEnd = allDates.Count > 0 ? allDates.Max() : (DateOnly?)null;

        logger.LogInformation(
            "Completed transaction sync for user={UserId}. Added={Added} Modified={Modified} Removed={Removed} TotalFetched={TotalFetched} BatchCount={TotalBatches} DateRange={StartDate}-{EndDate}",
            userId, totalAdded, totalModified, totalRemoved, totalFetched, totalBatches, globalStart, globalEnd);

        var syncInfo = new PlaidSyncInfo(null, DateTimeOffset.UtcNow, globalStart, globalEnd, totalAdded,
            totalModified, totalRemoved, totalFetched, totalBatches);
        if (lastSyncInfo is not null)
        {
            syncInfo = syncInfo with
            {
                InstitutionName = lastSyncInfo.InstitutionName, 
                LastSyncedAt = lastSyncInfo.LastSyncedAt
            };
        }

        return syncInfo;
    }
    
    /// <summary>
    /// Returns the most recent persisted sync summary for a user, if any.
    /// </summary>
    public async Task<PlaidSyncInfo?> GetLastSyncInfoAsync(Guid userId, CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("GetLastSyncInfo");
        await using var db = await dbFactory.CreateDbContextAsync(ct);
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
                x.r.BatchCount,
                x.r.Cursor,
                x.r.HasMore,
                x.r.Trigger,
                x.r.DurationMs,
                x.r.ErrorMessage))
            .FirstOrDefaultAsync(ct);

        return result;
    }

    
    // Runs the full sync pipeline for a single PlaidItem: fetch, apply changes, record audit row, refresh balances.
    private async Task<PlaidSyncInfo> SyncItemAsync(int itemId, string trigger, CancellationToken ct)
    {
        // helper method persisting transactions and sync records after the fact
        async Task<PlaidSyncInfo> PersistSyncData(
            AppDbContext db, 
            PlaidItem item, 
            SyncWindow syncWindow, 
            (string? Trigger, double DurationMs) metadata)
        {
            var syncResult = await transactionService.ApplySyncDeltaAsync(
                item.UserId, 
                syncWindow.Added, 
                syncWindow.Modified, 
                syncWindow.RemovedTransactionIds, 
                ct);
            var (added, modified, removed) = (syncResult.Added, syncResult.Modified, syncResult.Deleted);

            var changedDates = syncWindow.Added
                .Concat(syncWindow.Modified)
                .Where(w => w.Date != DateTime.MinValue)
                .Select(w => DateOnly.FromDateTime(w.Date))
                .ToList();

            var fetchStart = changedDates.Count > 0 ? changedDates.Min() : (DateOnly?)null;
            var fetchEnd = changedDates.Count > 0 ? changedDates.Max() : (DateOnly?)null;
            var now = DateTimeOffset.UtcNow;

            db.PlaidSyncRecords.Add(new PlaidSyncRecord
            {
                PlaidItemFk = item.Id,
                PlaidItemId = item.PlaidItemId,
                SyncedAt = now,
                FetchRangeStart = fetchStart,
                FetchRangeEnd = fetchEnd,
                Added = added,
                Modified = modified,
                Removed = removed,
                TotalFetched = syncWindow.TotalFetched,
                BatchCount = syncWindow.BatchCount,
                Cursor = syncWindow.NextCursor,
                HasMore = syncWindow.HasMore,
                Trigger = metadata.Trigger,
                DurationMs = (long)metadata.DurationMs,
                ErrorMessage = null 
            });

            item.Cursor = syncWindow.NextCursor;
            await db.SaveChangesAsync(ct);

            logger.LogInformation("Applying sync delta. item_id={ItemId} added={Added} modified={Modified} removed={Removed}", item.PlaidItemId, added, modified, removed);

            return new PlaidSyncInfo(
                item.InstitutionName,
                now,
                fetchStart,
                fetchEnd,
                added,
                modified,
                removed,
                syncWindow.TotalFetched,
                syncWindow.BatchCount,
                syncWindow.NextCursor,
                syncWindow.HasMore,
                metadata.Trigger,
                (long)metadata.DurationMs,
                null);
        }
        
        
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var item = await db.PlaidItems.FindAsync([itemId], ct);
        if (item is null) 
            throw new InvalidOperationException("Plaid item not found.");

        logger.LogInformation("Syncing Plaid item. item_id={ItemId} plaid_item_id={PlaidItemId} environment={Environment} trigger={Trigger}", itemId, item.PlaidItemId, item.Environment, trigger);

        var client = plaidClientFactory.GetClient(item.Environment);
        var startTime = System.Diagnostics.Stopwatch.GetTimestamp();
        SyncWindow syncWindow;
        try
        {
            syncWindow = await FetchSyncWindowAsync(client, item.AccessToken, item.Cursor, ct);
        }
        catch (Exception ex)
        {
            logger.LogError("Transaction sync fetch failed. item_id={ItemId} plaid_item_id={PlaidItemId} error={Error}", itemId, item.PlaidItemId, ex.Message);
            db.PlaidSyncRecords.Add(new PlaidSyncRecord
            {
                PlaidItemFk = item.Id,
                PlaidItemId = item.PlaidItemId,
                SyncedAt = DateTimeOffset.UtcNow,
                Trigger = trigger,
                ErrorMessage = ex.Message
            });
            await db.SaveChangesAsync(ct);
            throw;
        }

        var durationMs = System.Diagnostics.Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;
        
        logger.LogInformation("Fetch completed. item_id={ItemId} batches={BatchCount} total_fetched={TotalFetched} duration_ms={DurationMs}", itemId, syncWindow.BatchCount, syncWindow.TotalFetched, (long)durationMs);
        
        // enrichment via our pipeline
        var allToEnrich = syncWindow.Added.Concat(syncWindow.Modified).ToList();
        logger.LogInformation("Enriching {TransactionCount} transactions. item_id={ItemId}", allToEnrich.Count, itemId);
        await enrichmentOrchestrator.EnrichAsync(allToEnrich, ct);
        logger.LogInformation("Enrichment completed. item_id={ItemId}", itemId);

        var syncInfo = await PersistSyncData(db, item, syncWindow, (trigger, durationMs));
        return syncInfo;
    }
    
    // Pages through Plaid's transactions/sync endpoint until has_more is false, collecting added/modified/removed lists.
    // Retries from scratch if Plaid returns TRANSACTIONS_SYNC_MUTATION_DURING_PAGINATION mid-page.
    private async Task<SyncWindow> FetchSyncWindowAsync(PlaidClient client, string accessToken, string? startingCursor, CancellationToken ct)
    {
        var originalCursor = startingCursor;
        var retryLimit = Math.Max(0, plaidWebhookOptions.MutationRetryLimit);
        logger.LogInformation("Starting fetch window. cursor={Cursor} retry_limit={RetryLimit}", originalCursor, retryLimit);

        for (var attempt = 0; attempt <= retryLimit; attempt++)
        {
            var cursor = originalCursor;
            var hasMore = true;
            var batchCount = 0;
            var mutationDuringPagination = false;
            var added = new List<Transaction>();
            var modified = new List<Transaction>();
            var removed = new List<string>();

            logger.LogInformation("Fetch attempt {Attempt}/{MaxAttempts}", attempt + 1, retryLimit + 1);

            while (hasMore 
                   && !ct.IsCancellationRequested)
            {
                ct.ThrowIfCancellationRequested();

                if (batchCount >= 100) // Safety break
                {
                    logger.LogWarning("Safety break: batch count reached 100");
                    break;
                }

                var sync = await client.TransactionsSyncAsync(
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
                        && batchCount > 0;

                    if (isMutationDuringPagination)
                    {
                        logger.LogWarning("Mutation during pagination detected at batch {BatchCount}", batchCount);
                        mutationDuringPagination = true;
                        break;
                    }

                    var message = sync.Error?.ErrorMessage ?? "Unknown Plaid sync error.";
                    logger.LogError("Plaid sync API error. code={ErrorCode} message={ErrorMessage}", errorCode, message);
                    throw new InvalidOperationException($"Plaid transactions/sync failed [{errorCode ?? "unknown_error"}]: {message}");
                }

                batchCount++;
                added.AddRange(sync.Added.Select(mapper.MapTransaction));
                modified.AddRange(sync.Modified.Select(mapper.MapTransaction));
                removed.AddRange(sync.Removed.Select(r => r.TransactionId));

                logger.LogInformation("Batch {BatchCount} processed. added={Added} modified={Modified} removed={Removed} has_more={HasMore}", 
                    batchCount, sync.Added.Count, sync.Modified.Count, sync.Removed.Count, sync.HasMore);

                cursor = sync.NextCursor;
                hasMore = sync.HasMore;
            }

            if (mutationDuringPagination)
            {
                if (attempt < retryLimit)
                {
                    logger.LogInformation("Retrying fetch window due to mutation. attempt={Attempt}/{MaxAttempts}", attempt + 2, retryLimit + 1);
                    continue;
                }

                logger.LogError("Max retries exceeded ({RetryLimit}) due to pagination mutations", retryLimit);
                throw new InvalidOperationException("Plaid sync failed repeatedly due pagination mutations. Retry later.");
            }

            logger.LogInformation("Fetch window complete. total_batches={BatchCount} total_added={Added} total_modified={Modified} total_removed={Removed}", 
                batchCount, added.Count, modified.Count, removed.Count);

            return new SyncWindow(
                cursor,
                batchCount,
                hasMore,
                added,
                modified,
                removed);
        }

        logger.LogError("Fetch window exhausted retries unexpectedly");
        throw new InvalidOperationException("Plaid sync exhausted retries unexpectedly.");
    }



    private sealed record SyncWindow(
        string? NextCursor,
        int BatchCount,
        bool HasMore,
        List<Transaction> Added,
        List<Transaction> Modified,
        List<string> RemovedTransactionIds)
    {
        public int TotalFetched => Added.Count + Modified.Count + RemovedTransactionIds.Count;
    }
}
