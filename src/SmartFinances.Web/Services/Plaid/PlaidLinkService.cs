using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Services.Plaid;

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

public sealed class PlaidLinkService(IPlaidClient plaidClient, AppDbContext db)
{
    public Task<string> CreateLinkTokenAsync(int userId, CancellationToken ct = default)
        => plaidClient.CreateLinkTokenAsync(userId.ToString(), ct);

    public async Task LinkAccountAsync(string publicToken, int userId, CancellationToken ct = default)
    {
        var exchangeResult = await plaidClient.ExchangePublicTokenAsync(publicToken, ct);
        var accounts = await plaidClient.GetAccountsAsync(exchangeResult.AccessToken, ct);

        // Insert PlaidItem
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO PlaidItems (UserId, PlaidItemId, AccessToken, Cursor, CreatedAtUtc)
            VALUES ({0}, {1}, {2}, NULL, datetime('now'))
            """,
            userId, exchangeResult.ItemId, exchangeResult.AccessToken);

        // Get the new item's id
        var itemId = await db.Database.SqlQueryRaw<int>("SELECT last_insert_rowid() AS Value")
            .FirstAsync(ct);

        // Insert PlaidAccounts
        foreach (var account in accounts)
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
                account.Type,
                account.Subtype,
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
    public async Task<int> SyncTransactionsAsync(int userId, CancellationToken ct = default)
    {
        var items = await db.Database.SqlQueryRaw<PlaidItemRow>(
            "SELECT Id, AccessToken, Cursor FROM PlaidItems WHERE UserId = {0}",
            userId)
            .ToListAsync(ct);

        var totalInserted = 0;

        foreach (var item in items)
        {
            var cursor = item.Cursor;
            var hasMore = true;

            while (hasMore)
            {
                ct.ThrowIfCancellationRequested();
                var sync = await plaidClient.SyncTransactionsAsync(item.AccessToken, cursor, ct);

                foreach (var t in sync.Added)
                {
                    var type = t.Amount >= 0 ? "Debit" : "Credit";
                    var amount = Math.Abs(t.Amount);
                    var date = t.Date.ToDateTime(TimeOnly.MinValue);

                    var category = t.PersonalFinanceCategory?.Primary is { } primary
                        ? ToTitleCase(primary)
                        : null;

                    var rows = await db.Database.ExecuteSqlRawAsync(
                        """
                        INSERT OR IGNORE INTO Transactions (Filter, Date, Description, SubDescription, Merchant, Category, Type, Amount, Balance)
                        VALUES ({0}, {1}, {2}, {3}, {4}, {5}, {6}, {7}, 0)
                        """,
                        t.TransactionId,
                        date.ToString("o"),
                        t.Name,
                        t.AccountId,
                        t.MerchantName is not null ? (object)t.MerchantName : DBNull.Value,
                        category is not null ? (object)category : DBNull.Value,
                        type,
                        amount);

                    totalInserted += rows;
                }

                cursor = sync.NextCursor;
                hasMore = sync.HasMore;
            }

            await db.Database.ExecuteSqlRawAsync(
                "UPDATE PlaidItems SET Cursor = {0} WHERE Id = {1}",
                cursor, item.Id);

            // Step A — Refresh account balances
            var freshAccounts = await plaidClient.GetAccountsAsync(item.AccessToken, ct);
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

        return totalInserted;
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
    }
}
