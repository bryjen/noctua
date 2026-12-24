using System.Diagnostics;
using Going.Plaid.Transactions;
using Going.Plaid.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartFinances.Data;
using SmartFinances.Models.Enums.Transactions;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Correlation;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Transactions;

namespace SmartFinances.Services.Plaid.Sync;

public sealed record RecurringItemSnapshot(
    int PlaidItemFk,
    string? InstitutionName,
    PlaidEnvironment Environment,
    DateTimeOffset FetchedAt,
    DateTimeOffset? UpdatedDatetime,
    string? RequestId,
    string? ErrorMessage,
    string? RawResponseJson);

public sealed record PlaidRecurringCache(
    IReadOnlyList<RecurringItemSnapshot> Items,
    IReadOnlyList<RecurringTransaction> Streams);

/// Executes Plaid recurring transaction sync workflows and writes sync outcomes to RecurringTransactions.
/// Owns Plaid API calls, snapshot creation for audit trail, and delegating upserts to RecurringTransactionService.
public sealed class PlaidRecurringSyncService(
    PlaidClientFactory plaidClientFactory,
    IDbContextFactory<AppDbContext> dbFactory,
    RecurringTransactionService recurringService,
    IOperationContext operationContext,
    ILogger<PlaidRecurringSyncService> logger)
{
    public async Task<PlaidRecurringCache> RefreshAsync(Guid userId, CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("RefreshRecurring");
        logger.LogInformation("Starting recurring refresh for user={UserId}", userId);

        try
        {
            var syncResult = await SyncRecurringAsync(userId, "Manual", ct);
            logger.LogInformation("Sync service completed. created={Created} updated={Updated} stale={Stale} errors={Errors}",
                syncResult.Created, syncResult.Updated, syncResult.Stale, syncResult.Errors);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "PlaidRecurringSyncService.SyncRecurringAsync threw exception. user_id={UserId}", userId);
            throw;
        }

        return await GetLatestForUserAsync(userId, ct);
    }

    // returns `PlaidRecurringCache`, which might not be ideal for user facing operations (because we'd like to filter
    // on `IsActive`, but standard usage would include discarding it and fetching from `RecurringTransactionService` again
    //
    // internal as it is primarily exposed for debug systems
    internal async Task<PlaidRecurringCache> GetLatestForUserAsync(Guid userId, CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("GetLatestRecurring");
        logger.LogDebug("Fetching latest recurring transactions for user={UserId}", userId);

        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var transactions = await db.RecurringTransactions
            .Where(t => t.UserId == userId && t.Source == RecurringSource.PlaidDetected)
            .AsNoTracking()
            .ToListAsync(ct);

        logger.LogInformation("Latest recurring data fetched. total_recurring_tx={RecurringTxCount}", transactions.Count);
        return new PlaidRecurringCache([], transactions);
    }

    // the actual sync orchestrator
    private async Task<RecurringSyncResult> SyncRecurringAsync(
        Guid userId, 
        string trigger = "Manual", 
        CancellationToken ct = default)
    {
        using var op = operationContext.BeginOperation("SyncRecurring");
        logger.LogInformation("Starting recurring sync for user={UserId} trigger={Trigger}", userId, trigger);
        
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var items = await db.PlaidItems
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

        if (items.Count == 0)
        {
            logger.LogInformation("No linked Plaid items for user={UserId}", userId);
            return new RecurringSyncResult(0, 0, 0, 0);
        }

        logger.LogInformation("Processing {ItemCount} Plaid item(s)", items.Count);

        // STEP 1: Mark ALL existing Plaid-sourced streams as potentially inactive
        var markedCount = await recurringService.MarkAllPlaidStreamsInactiveAsync(userId, ct);
        logger.LogDebug("Marked {Count} existing Plaid streams as inactive", markedCount);

        var totalCreated = 0;
        var totalUpdated = 0;
        var totalErrors = 0;

        // STEP 2: Process each Plaid item
        foreach (var item in items)
        {
            var itemResult = await SyncItemAsync(item, userId, trigger, ct);
            totalCreated += itemResult.Created;
            totalUpdated += itemResult.Updated;
            totalErrors += itemResult.Errors;
        }

        // STEP 3: Count stale streams (IsPlaidActive = false after sync)
        var staleCount = await recurringService.GetStaleStreamCountAsync(userId, ct);

        logger.LogInformation(
            "Recurring sync completed. user={UserId} created={Created} updated={Updated} stale={Stale} errors={Errors}",
            userId, totalCreated, totalUpdated, staleCount, totalErrors);

        return new RecurringSyncResult(totalCreated, totalUpdated, staleCount, totalErrors);
    }

    private async Task<ItemSyncResult> SyncItemAsync(
        PlaidItem item, 
        Guid userId,
        string trigger,
        CancellationToken ct)
    {
        logger.LogDebug("Syncing recurring for item={PlaidItemId}", item.PlaidItemId);
        
        var startTime = Stopwatch.GetTimestamp();
        var apiResult = await FetchRecurringFromPlaidAsync(item, ct);
        var durationMs = Stopwatch.GetElapsedTime(startTime).TotalMilliseconds;

        if (apiResult.hasError)
        {
            logger.LogDebug("Skipping upsert for item={PlaidItemId} due to API error", item.PlaidItemId);
            return new ItemSyncResult(0, 0, 0, 1);
        }

        var upsertStats = await UpsertAllStreamsAsync(userId, item.Id, apiResult.Streams, ct);

        logger.LogInformation(
            "Recurring sync for item={PlaidItemId}. plaid_streams={PlaidCount} recurring_created={RecurringCreated} recurring_updated={RecurringUpdated} duration_ms={DurationMs}",
            item.PlaidItemId, apiResult.Streams.Count, upsertStats.Created, upsertStats.Updated, (long)durationMs);

        return new ItemSyncResult(upsertStats.Created, upsertStats.Updated, apiResult.Streams.Count, 0);
    }

    private async Task<PlaidApiResult> FetchRecurringFromPlaidAsync(PlaidItem item, CancellationToken ct)
    {
        var client = plaidClientFactory.GetClient(item.Environment);
        TransactionsRecurringGetResponse? response = null;
        string? errorMessage = null;

        try
        {
            var request = new TransactionsRecurringGetRequest
            {
                AccessToken = item.AccessToken,
                Options = new TransactionsRecurringGetRequestOptions
                {
                    PersonalFinanceCategoryVersion = PersonalFinanceCategoryVersion.V2
                },
                ShowRawJson = true
            };

            response = await client.TransactionsRecurringGetAsync(request);

            if (!string.IsNullOrEmpty(response.RawJson))
            {
                logger.LogTrace("Plaid recurring API raw response. item={PlaidItemId} raw_json={RawJson}", 
                    item.PlaidItemId, response.RawJson);
            }

            if (!response.IsSuccessStatusCode || response.Error is not null)
            {
                var code = response.Error?.ErrorCode ?? "unknown_error";
                var message = response.Error?.ErrorMessage ?? "Unknown Plaid error";
                errorMessage = $"[{code}]: {message}";
                logger.LogWarning("Plaid recurring API error. item={PlaidItemId} error={Error}", 
                    item.PlaidItemId, errorMessage);
            }
        }
        catch (Exception ex)
        {
            errorMessage = ex.Message;
            logger.LogError(ex, "Exception calling Plaid recurring API. item={PlaidItemId}", item.PlaidItemId);
        }

        if (response is null || errorMessage is not null)
        {
            return new PlaidApiResult([], hasError: true);
        }

        var allStreams = (response.InflowStreams ?? [])
            .Concat(response.OutflowStreams ?? [])
            .ToList();

        logger.LogDebug("Fetched {StreamCount} recurring transactions. inflow={InflowCount} outflow={OutflowCount}", 
            allStreams.Count, response.InflowStreams?.Count ?? 0, response.OutflowStreams?.Count ?? 0);

        return new PlaidApiResult(allStreams, hasError: false);
    }

    private async Task<UpsertStats> UpsertAllStreamsAsync(Guid userId, int itemId, IReadOnlyList<TransactionStream> streams, CancellationToken ct)
    {
        var created = 0;
        var updated = 0;

        foreach (var stream in streams)
        {
            logger.LogDebug("Upserting recurring transaction. stream_id={StreamId} merchant={Merchant} first_date={FirstDate}", 
                stream.StreamId, stream.MerchantName, stream.FirstDate);
                
            var upsertResult = await recurringService.UpsertFromPlaidAsync(userId, itemId, stream, ct);

            if (upsertResult.WasCreated) 
            {
                created++;
                logger.LogDebug("Created recurring transaction. stream_id={StreamId} recurring_tx_id={RecurringTxId}", 
                    stream.StreamId, upsertResult.RecordId);
            }
            else 
            {
                updated++;
                logger.LogDebug("Updated recurring transaction. stream_id={StreamId} recurring_tx_id={RecurringTxId}", 
                    stream.StreamId, upsertResult.RecordId);
            }
        }

        return new UpsertStats(created, updated);
    }

    /// Result of a full recurring sync execution across all user PlaidItems.
    record RecurringSyncResult( int Created, int Updated, int Stale, int Errors);

    /// Result of syncing a single PlaidItem.
    record ItemSyncResult(int Created,int Updated,int PlaidStreamCount,int Errors);

    private record PlaidApiResult(IReadOnlyList<TransactionStream> Streams, bool hasError);
    private record UpsertStats(int Created, int Updated);
}
