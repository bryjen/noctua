using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Executes Plaid transaction-sync workflows and writes sync outcomes to local persistence.
/// Owns cursor paging, transaction inserts, sync-history rows, and post-sync account balance refresh.
/// </summary>
public sealed class PlaidTransactionSyncService(PlaidClient plaidClient, AppDbContext db, PlaidTransactionMapper mapper)
{
    /// <summary>
    /// Syncs transactions for all linked Plaid items for the user.
    /// </summary>
    public async Task<PlaidSyncInfo> SyncTransactionsAsync(Guid userId, int maxPages = 5, CancellationToken ct = default)
    {
        var items = await db.PlaidItems
            .Where(i => i.UserId == userId)
            .ToListAsync(ct);

        var totalAdded = 0;
        var totalModified = 0;
        var totalRemoved = 0;
        var allAddedDates = new List<DateOnly>();
        PlaidSyncInfo? lastSyncInfo = null;

        foreach (var item in items)
        {
            var cursor = item.Cursor;
            var hasMore = true;
            var itemAdded = 0;
            var itemModified = 0;
            var itemRemoved = 0;
            var itemTotalFetched = 0;
            var itemPagesFetched = 0;
            var itemDates = new List<DateOnly>();

            while (hasMore && itemPagesFetched < maxPages)
            {
                ct.ThrowIfCancellationRequested();
                var sync = await plaidClient.TransactionsSyncAsync(
                    new TransactionsSyncRequest { AccessToken = item.AccessToken, Cursor = cursor, Count = 100 });

                itemPagesFetched++;
                itemTotalFetched += sync.Added.Count + sync.Modified.Count + sync.Removed.Count;

                // Batch insert transactions for this page
                var incoming = sync.Added.Select(t => mapper.MapAddedTransaction(t)).ToList();
                if (incoming.Count > 0)
                {
                    var incomingIds = incoming.Select(m => m.TransactionId).ToHashSet();
                    var existing = await db.Transactions
                        .Where(t => incomingIds.Contains(t.Filter))
                        .Select(t => t.Filter)
                        .ToHashSetAsync(ct);

                    var toAdd = incoming
                        .Where(m => !existing.Contains(m.TransactionId))
                        .Select(m => new Transaction
                        {
                            Filter = m.TransactionId,
                            Date = m.DateTime,
                            Description = m.Description,
                            SubDescription = m.AccountId,
                            Merchant = m.Merchant,
                            Category = m.Category,
                            PlaidPrimaryCategory = Enum.Parse<PlaidPrimaryCategory>(m.PlaidPrimaryCategory, ignoreCase: true),
                            Type = m.Type,
                            Amount = m.Amount,
                            Balance = 0m,
                            Pending = m.Pending == 1,
                            AuthorizedDate = m.AuthorizedDate is not null ? DateOnly.Parse(m.AuthorizedDate) : null,
                            PaymentChannel = m.PaymentChannel,
                            Currency = m.Currency,
                            DetailedCategory = m.DetailedCategory,
                            PlaidDetailedCategory = Enum.Parse<PlaidDetailedCategory>(m.PlaidDetailedCategory, ignoreCase: true),
                            RawPrimaryCategory = m.RawPrimaryCategory,
                            RawDetailedCategory = m.RawDetailedCategory,
                            ConfidenceLevel = m.ConfidenceLevel,
                            LogoUrl = m.LogoUrl,
                            Website = m.Website,
                            NameClean = m.Name
                        })
                        .ToList();

                    db.Transactions.AddRange(toAdd);
                    await db.SaveChangesAsync(ct);
                    itemAdded += toAdd.Count;

                    foreach (var writeModel in incoming.Where(m => !existing.Contains(m.TransactionId)))
                    {
                        if (writeModel.Date != DateOnly.MinValue)
                        {
                            itemDates.Add(writeModel.Date);
                        }
                    }
                }

                itemModified += sync.Modified.Count;
                itemRemoved += sync.Removed.Count;

                cursor = sync.NextCursor;
                hasMore = sync.HasMore;
            }

            totalAdded += itemAdded;
            totalModified += itemModified;
            totalRemoved += itemRemoved;
            allAddedDates.AddRange(itemDates);

            var fetchStart = itemDates.Count > 0 ? itemDates.Min() : (DateOnly?)null;
            var fetchEnd = itemDates.Count > 0 ? itemDates.Max() : (DateOnly?)null;
            var now = DateTimeOffset.UtcNow;

            db.PlaidSyncRecords.Add(new PlaidSyncRecord
            {
                PlaidItemFk = item.Id,
                SyncedAt = now,
                FetchRangeStart = fetchStart,
                FetchRangeEnd = fetchEnd,
                Added = itemAdded,
                Modified = itemModified,
                Removed = itemRemoved,
                TotalFetched = itemTotalFetched,
                PagesFetched = itemPagesFetched
            });
            await db.SaveChangesAsync(ct);

            lastSyncInfo = new PlaidSyncInfo(item.InstitutionName, now, fetchStart, fetchEnd, itemAdded, itemModified, itemRemoved, itemTotalFetched, itemPagesFetched);

            await db.PlaidItems
                .Where(i => i.Id == item.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(i => i.Cursor, cursor), ct);

            var freshAccountsResponse = await plaidClient.AccountsGetAsync(
                new AccountsGetRequest { AccessToken = item.AccessToken });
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

        var globalStart = allAddedDates.Count > 0 ? allAddedDates.Min() : (DateOnly?)null;
        var globalEnd = allAddedDates.Count > 0 ? allAddedDates.Max() : (DateOnly?)null;
        return lastSyncInfo ?? new PlaidSyncInfo(null, DateTimeOffset.UtcNow, globalStart, globalEnd, totalAdded, totalModified, totalRemoved, 0, 0);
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

}
