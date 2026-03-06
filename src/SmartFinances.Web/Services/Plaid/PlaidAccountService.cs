using System.Globalization;
using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Handles Plaid account-linking operations and account-level queries.
/// This service owns link-token creation, public-token exchange, and persisted linked-account lookups.
/// </summary>
public sealed class PlaidAccountService(PlaidClient plaidClient, AppDbContext db)
{
    /// <summary>
    /// Creates a Plaid Link token for the given SmartFinances user.
    /// </summary>
    public async Task<string> CreateLinkTokenAsync(int userId, CancellationToken ct = default)
    {
        var response = await plaidClient.LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = "SmartFinances",
            User = new LinkTokenCreateRequestUser { ClientUserId = userId.ToString(CultureInfo.InvariantCulture) },
            Products = [Products.Transactions],
            CountryCodes = [CountryCode.Us, CountryCode.Ca],
            Language = Language.English,
        });

        return response.LinkToken;
    }

    /// <summary>
    /// Exchanges a Plaid public token, creates a persisted Plaid item row,
    /// and stores all linked accounts returned by Plaid.
    /// </summary>
    public async Task LinkAccountAsync(string publicToken, int userId, string? institutionName = null, CancellationToken ct = default)
    {
        var exchange = await plaidClient.ItemPublicTokenExchangeAsync(
            new ItemPublicTokenExchangeRequest { PublicToken = publicToken });

        var accountsResponse = await plaidClient.AccountsGetAsync(
            new AccountsGetRequest { AccessToken = exchange.AccessToken });

        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO PlaidItems (UserId, PlaidItemId, AccessToken, Cursor, CreatedAtUtc, InstitutionName)
            VALUES ({0}, {1}, {2}, NULL, datetime('now'), {3})
            """,
            userId, exchange.ItemId, exchange.AccessToken, (object?)institutionName);

        var itemId = await db.Database.SqlQueryRaw<int>("SELECT last_insert_rowid() AS Value")
            .FirstAsync(ct);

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

    /// <summary>
    /// Returns all linked Plaid accounts for a user.
    /// </summary>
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

    /// <summary>
    /// Returns whether the user has at least one linked Plaid item.
    /// </summary>
    public async Task<bool> IsLinkedAsync(int userId, CancellationToken ct = default)
    {
        var count = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM PlaidItems WHERE UserId = {0}",
            userId)
            .FirstAsync(ct);

        return count > 0;
    }
}
