using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Services.Plaid;

public sealed record PlaidSyncInfo(
    string? InstitutionName,
    DateTimeOffset? LastSyncedAt,
    DateOnly? FetchRangeStart,
    DateOnly? FetchRangeEnd,
    int Added,
    int Modified,
    int Removed,
    int TotalFetched,
    int PagesFetched);

public sealed class LinkedAccountView
{
    public int Id { get; set; }
    public required string PlaidAccountId { get; set; }
    public required string Name { get; set; }
    public string? OfficialName { get; set; }
    public string? Mask { get; set; }
    public required string Type { get; set; }
    public string? Subtype { get; set; }
    public decimal? CurrentBalance { get; set; }
    public decimal? AvailableBalance { get; set; }
    public string? Currency { get; set; }
}

public sealed class PlaidLinkService(PlaidClient plaidClient, AppDbContext db)
{
    public async Task<string> CreateLinkTokenAsync(int userId, CancellationToken ct = default)
    {
        var response = await plaidClient.LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = "SmartFinances",
            User = new LinkTokenCreateRequestUser { ClientUserId = userId.ToString() },
            Products = [Products.Transactions],
            CountryCodes = [CountryCode.Us, CountryCode.Ca],
            Language = Language.English,
        });

        return response.LinkToken;
    }

    public async Task LinkAccountAsync(string publicToken, int userId, string? institutionName = null, CancellationToken ct = default)
    {
        var exchange = await plaidClient.ItemPublicTokenExchangeAsync(
            new ItemPublicTokenExchangeRequest { PublicToken = publicToken });

        var accountsResponse = await plaidClient.AccountsGetAsync(
            new AccountsGetRequest { AccessToken = exchange.AccessToken });

        // Insert PlaidItem
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO PlaidItems (UserId, PlaidItemId, AccessToken, Cursor, CreatedAtUtc, InstitutionName)
            VALUES ({0}, {1}, {2}, NULL, datetime('now'), {3})
            """,
            userId, exchange.ItemId, exchange.AccessToken, (object?)institutionName);

        // Get the new item's id
        var itemId = await db.Database.SqlQueryRaw<int>("SELECT last_insert_rowid() AS Value")
            .FirstAsync(ct);

        // Insert PlaidAccounts
        foreach (var account in accountsResponse.Accounts)
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO PlaidAccounts (PlaidItemFk, PlaidAccountId, Name, OfficialName, Mask, Type, Subtype, CurrentBalance, AvailableBalance, Currency)
                VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8}, {9})
                """,
                itemId,
                account.AccountId,
                account.Name,
                account.OfficialName,
                account.Mask,
                account.Type.ToString(),
                account.Subtype?.ToString(),
                account.Balances.Current.HasValue ? (object)account.Balances.Current.Value : DBNull.Value,
                account.Balances.Available.HasValue ? (object)account.Balances.Available.Value : DBNull.Value,
                account.Balances.IsoCurrencyCode);
        }
    }

    public async Task<List<LinkedAccountView>> GetLinkedAccountsAsync(int userId, CancellationToken ct = default)
    {
        return await db.Database.SqlQueryRaw<LinkedAccountView>(
            """
            SELECT pa.Id, pa.PlaidAccountId, pa.Name, pa.OfficialName, pa.Mask,
                   pa.Type, pa.Subtype, pa.CurrentBalance, pa.AvailableBalance, pa.Currency
            FROM PlaidAccounts pa
            INNER JOIN PlaidItems pi ON pa.PlaidItemFk = pi.Id
            WHERE pi.UserId = {0}
            """,
            userId)
            .ToListAsync(ct);
    }

    public async Task<bool> IsLinkedAsync(int userId, CancellationToken ct = default)
    {
        var count = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM PlaidItems WHERE UserId = {0}",
            userId)
            .FirstAsync(ct);

        return count > 0;
    }

    /// <summary>
    /// Syncs transactions for all linked items belonging to the user.
    /// Uses Transaction.Filter to store the Plaid transaction_id for deduplication (INSERT OR IGNORE).
    /// Returns the total number of new transactions inserted.
    /// </summary>
    public async Task<PlaidSyncInfo> SyncTransactionsAsync(int userId, int maxPages = 5, CancellationToken ct = default)
    {
        var items = await db.Database.SqlQueryRaw<PlaidItemRow>(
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

                foreach (var t in sync.Added)
                {
                    var amount = t.Amount ?? 0m;
                    var type = amount >= 0 ? "Debit" : "Credit";
                    amount = Math.Abs(amount);
                    var date = t.Date ?? DateOnly.MinValue;
                    var dateTime = date.ToDateTime(TimeOnly.MinValue);

#pragma warning disable CS0612
                    var category = t.PersonalFinanceCategory?.Primary is { } primary
                        ? ToTitleCase(primary.ToString())
                        : null;

                    var detailedCategory = t.PersonalFinanceCategory?.Detailed is { } detailed
                        ? ToTitleCase(detailed.ToString())
                        : null;
#pragma warning restore CS0612

                    var rows = await db.Database.ExecuteSqlRawAsync(
                        """
                        INSERT OR IGNORE INTO Transactions (Filter, Date, Description, SubDescription, Merchant, Category, Type, Amount, Balance,
                            Pending, AuthorizedDate, PaymentChannel, Currency, DetailedCategory, ConfidenceLevel, LogoUrl, Website, NameClean)
                        VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, 0,
                            {8}, {9}, {10}, {11}, {12}, {13}, {14}, {15}, {16})
                        """,
                        t.TransactionId,
                        dateTime.ToString("o"),
                        t.OriginalDescription ?? t.Name,
                        t.AccountId,
                        (object?)t.MerchantName,
                        (object?)category,
                        type,
                        amount,
                        (t.Pending == true) ? 1 : 0,
                        t.AuthorizedDate.HasValue ? (object?)t.AuthorizedDate.Value.ToString("yyyy-MM-dd") : null,
                        (object?)t.PaymentChannel?.ToString(),
                        (object?)t.IsoCurrencyCode,
                        (object?)detailedCategory,
                        (object?)t.PersonalFinanceCategory?.ConfidenceLevel?.ToString(),
                        (object?)t.LogoUrl,
                        (object?)t.Website,
                        (object?)t.Name);

                    itemAdded += rows;
                    if (rows > 0 && date != DateOnly.MinValue)
                        itemDates.Add(date);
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
            var fetchEnd   = itemDates.Count > 0 ? itemDates.Max() : (DateOnly?)null;
            var now = DateTimeOffset.UtcNow;

            await db.Database.ExecuteSqlRawAsync(
                """
                INSERT INTO PlaidSyncRecords (PlaidItemFk, SyncedAt, FetchRangeStart, FetchRangeEnd, Added, Modified, Removed, TotalFetched, PagesFetched)
                VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, {8})
                """,
                item.Id,
                now.ToString("o"),
                fetchStart.HasValue ? (object?)fetchStart.Value.ToString("yyyy-MM-dd") : null,
                fetchEnd.HasValue   ? (object?)fetchEnd.Value.ToString("yyyy-MM-dd")   : null,
                itemAdded, itemModified, itemRemoved, itemTotalFetched, itemPagesFetched);

            lastSyncInfo = new PlaidSyncInfo(item.InstitutionName, now, fetchStart, fetchEnd, itemAdded, itemModified, itemRemoved, itemTotalFetched, itemPagesFetched);

            await db.Database.ExecuteSqlRawAsync(
                "UPDATE PlaidItems SET Cursor = {0} WHERE Id = {1}",
                cursor, item.Id);

            // Step A — Refresh account balances
            var freshAccountsResponse = await plaidClient.AccountsGetAsync(
                new AccountsGetRequest { AccessToken = item.AccessToken });
            var freshAccounts = freshAccountsResponse.Accounts;

            foreach (var acct in freshAccounts)
            {
                await db.Database.ExecuteSqlRawAsync(
                    "UPDATE PlaidAccounts SET CurrentBalance = {0}, AvailableBalance = {1} WHERE PlaidAccountId = {2}",
                    acct.Balances.Current.HasValue ? (object)acct.Balances.Current.Value : DBNull.Value,
                    acct.Balances.Available.HasValue ? (object)acct.Balances.Available.Value : DBNull.Value,
                    acct.AccountId);
            }

            // Step B — Reconstruct running balance per account
            foreach (var acct in freshAccounts)
            {
                if (!acct.Balances.Current.HasValue)
                    continue;

                var txRows = await db.Database.SqlQueryRaw<TransactionBalanceRow>(
                    "SELECT Id, Amount, Type FROM Transactions WHERE SubDescription = {0} ORDER BY Date DESC, Id DESC",
                    acct.AccountId)
                    .ToListAsync(ct);

                var runningBalance = acct.Balances.Current.Value;
                foreach (var row in txRows)
                {
                    await db.Database.ExecuteSqlRawAsync(
                        "UPDATE Transactions SET Balance = {0} WHERE Id = {1}",
                        runningBalance, row.Id);

                    if (row.Type == "Debit")
                        runningBalance += row.Amount;
                    else
                        runningBalance -= row.Amount;
                }
            }
        }

        var globalStart = allAddedDates.Count > 0 ? allAddedDates.Min() : (DateOnly?)null;
        var globalEnd   = allAddedDates.Count > 0 ? allAddedDates.Max() : (DateOnly?)null;
        return lastSyncInfo ?? new PlaidSyncInfo(null, DateTimeOffset.UtcNow, globalStart, globalEnd, totalAdded, totalModified, totalRemoved, 0, 0);
    }

    public async Task<PlaidSyncInfo?> GetLastSyncInfoAsync(int userId, CancellationToken ct = default)
    {
        var rows = await db.Database.SqlQueryRaw<PlaidSyncInfoRow>(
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

        if (rows.Count == 0) return null;

        var row = rows[0];
        return new PlaidSyncInfo(
            row.InstitutionName,
            DateTimeOffset.Parse(row.SyncedAt),
            row.FetchRangeStart is not null ? DateOnly.Parse(row.FetchRangeStart) : null,
            row.FetchRangeEnd   is not null ? DateOnly.Parse(row.FetchRangeEnd)   : null,
            row.Added,
            row.Modified,
            row.Removed,
            row.TotalFetched,
            row.PagesFetched);
    }

    // Plaid categories are SCREAMING_SNAKE_CASE — convert to "Food And Drink"
    private static string ToTitleCase(string s)
        => string.Join(" ", s.Split('_').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..].ToLower()));

    private sealed class TransactionBalanceRow
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public required string Type { get; set; }
    }

    private sealed class PlaidItemRow
    {
        public int Id { get; set; }
        public required string AccessToken { get; set; }
        public string? Cursor { get; set; }
        public string? InstitutionName { get; set; }
    }

    private sealed class PlaidSyncInfoRow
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
