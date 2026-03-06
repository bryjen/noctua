using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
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
    public async Task<PlaidSyncInfo> SyncTransactionsAsync(int userId, int maxPages = 5, CancellationToken ct = default)
    {
        var items = await db.Database.SqlQueryRaw<PlaidItemSyncRow>(
            "SELECT Id, AccessToken, Cursor, InstitutionName FROM PlaidItems WHERE UserId = {0}",
            userId)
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

                foreach (var transaction in sync.Added)
                {
                    var writeModel = mapper.MapAddedTransaction(transaction);

                    var rows = await db.Database.ExecuteSqlRawAsync(
                        """
                        INSERT OR IGNORE INTO Transactions (Filter, Date, Description, SubDescription, Merchant, Category, PlaidPrimaryCategory, Type, Amount, Balance,
                            Pending, AuthorizedDate, PaymentChannel, Currency, DetailedCategory, PlaidDetailedCategory, RawPrimaryCategory, RawDetailedCategory,
                            ConfidenceLevel, LogoUrl, Website, NameClean)
                        VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, 0,
                            {9}, {10}, {11}, {12}, {13}, {14}, {15}, {16}, {17}, {18}, {19}, {20})
                        """,
                        writeModel.TransactionId,
                        writeModel.DateTime.ToString("o"),
                        writeModel.Description,
                        writeModel.AccountId,
                        (object?)writeModel.Merchant,
                        (object?)writeModel.Category,
                        writeModel.PlaidPrimaryCategory,
                        writeModel.Type,
                        writeModel.Amount,
                        writeModel.Pending,
                        (object?)writeModel.AuthorizedDate,
                        (object?)writeModel.PaymentChannel,
                        (object?)writeModel.Currency,
                        (object?)writeModel.DetailedCategory,
                        writeModel.PlaidDetailedCategory,
                        (object?)writeModel.RawPrimaryCategory,
                        (object?)writeModel.RawDetailedCategory,
                        (object?)writeModel.ConfidenceLevel,
                        (object?)writeModel.LogoUrl,
                        (object?)writeModel.Website,
                        (object?)writeModel.Name);

                    itemAdded += rows;
                    if (rows > 0 && writeModel.Date != DateOnly.MinValue)
                    {
                        itemDates.Add(writeModel.Date);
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

            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO PlaidSyncRecords (PlaidItemFk, SyncedAt, FetchRangeStart, FetchRangeEnd, Added, Modified, Removed, TotalFetched, PagesFetched)
                VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8})
                """,
                item.Id,
                now.ToString("o"),
                fetchStart.HasValue ? (object?)fetchStart.Value.ToString("yyyy-MM-dd") : null,
                fetchEnd.HasValue ? (object?)fetchEnd.Value.ToString("yyyy-MM-dd") : null,
                itemAdded, itemModified, itemRemoved, itemTotalFetched, itemPagesFetched);

            lastSyncInfo = new PlaidSyncInfo(item.InstitutionName, now, fetchStart, fetchEnd, itemAdded, itemModified, itemRemoved, itemTotalFetched, itemPagesFetched);

            await db.Database.ExecuteSqlRawAsync(
                "UPDATE PlaidItems SET Cursor = {0} WHERE Id = {1}",
                cursor, item.Id);

            var freshAccountsResponse = await plaidClient.AccountsGetAsync(
                new AccountsGetRequest { AccessToken = item.AccessToken });
            var freshAccounts = freshAccountsResponse.Accounts;

            foreach (var account in freshAccounts)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "UPDATE PlaidAccounts SET CurrentBalance = {0}, AvailableBalance = {1} WHERE PlaidAccountId = {2}",
                    account.Balances.Current.HasValue ? (object)account.Balances.Current.Value : DBNull.Value,
                    account.Balances.Available.HasValue ? (object)account.Balances.Available.Value : DBNull.Value,
                    account.AccountId);
            }

            foreach (var account in freshAccounts)
            {
                if (!account.Balances.Current.HasValue)
                {
                    continue;
                }

                var txRows = await db.Database.SqlQueryRaw<AccountTransactionBalanceRow>(
                    "SELECT Id, Amount, Type FROM Transactions WHERE SubDescription = {0} ORDER BY Date DESC, Id DESC",
                    account.AccountId)
                    .ToListAsync(ct);

                var runningBalance = account.Balances.Current.Value;
                foreach (var row in txRows)
                {
                    await db.Database.ExecuteSqlRawAsync(
                        "UPDATE Transactions SET Balance = {0} WHERE Id = {1}",
                        runningBalance, row.Id);

                    if (row.Type == "Debit")
                    {
                        runningBalance += row.Amount;
                    }
                    else
                    {
                        runningBalance -= row.Amount;
                    }
                }
            }
        }

        var globalStart = allAddedDates.Count > 0 ? allAddedDates.Min() : (DateOnly?)null;
        var globalEnd = allAddedDates.Count > 0 ? allAddedDates.Max() : (DateOnly?)null;
        return lastSyncInfo ?? new PlaidSyncInfo(null, DateTimeOffset.UtcNow, globalStart, globalEnd, totalAdded, totalModified, totalRemoved, 0, 0);
    }

    /// <summary>
    /// Returns the most recent persisted sync summary for a user, if any.
    /// </summary>
    public async Task<PlaidSyncInfo?> GetLastSyncInfoAsync(int userId, CancellationToken ct = default)
    {
        var rows = await db.Database.SqlQueryRaw<PlaidSyncHistoryRow>(
            """
            SELECT pi.InstitutionName, r.SyncedAt, r.FetchRangeStart, r.FetchRangeEnd, r.Added, r.Modified, r.Removed, r.TotalFetched, r.PagesFetched
            FROM PlaidSyncRecords r
            INNER JOIN PlaidItems pi ON r.PlaidItemFk = pi.Id
            WHERE pi.UserId = {0}
            ORDER BY r.SyncedAt DESC
            LIMIT 1
            """,
            userId)
            .ToListAsync(ct);

        if (rows.Count == 0)
        {
            return null;
        }

        var row = rows[0];
        return new PlaidSyncInfo(
            row.InstitutionName,
            DateTimeOffset.Parse(row.SyncedAt),
            row.FetchRangeStart is not null ? DateOnly.Parse(row.FetchRangeStart) : null,
            row.FetchRangeEnd is not null ? DateOnly.Parse(row.FetchRangeEnd) : null,
            row.Added,
            row.Modified,
            row.Removed,
            row.TotalFetched,
            row.PagesFetched);
    }

    /// <summary>
    /// Local projection for account-specific transaction rows used while reconstructing running balances.
    /// </summary>
    private sealed class AccountTransactionBalanceRow
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public required string Type { get; set; }
    }

    /// <summary>
    /// Local projection for persisted Plaid item cursor/access-token state.
    /// </summary>
    private sealed class PlaidItemSyncRow
    {
        public int Id { get; set; }
        public required string AccessToken { get; set; }
        public string? Cursor { get; set; }
        public string? InstitutionName { get; set; }
    }

    /// <summary>
    /// Local projection for the latest persisted Plaid sync history row.
    /// </summary>
    private sealed class PlaidSyncHistoryRow
    {
        public string? InstitutionName { get; set; }
        public required string SyncedAt { get; set; }
        public string? FetchRangeStart { get; set; }
        public string? FetchRangeEnd { get; set; }
        public int Added { get; set; }
        public int Modified { get; set; }
        public int Removed { get; set; }
        public int TotalFetched { get; set; }
        public int PagesFetched { get; set; }
    }
}
