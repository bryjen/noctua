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
    public async Task<string> CreateLinkTokenAsync(Guid userId, CancellationToken ct = default)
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

    /// <summary>
    /// Exchanges a Plaid public token, creates a persisted Plaid item row,
    /// and stores all linked accounts returned by Plaid.
    /// </summary>
    public async Task LinkAccountAsync(string publicToken, Guid userId, string? institutionName = null, CancellationToken ct = default)
    {
        var exchange = await plaidClient.ItemPublicTokenExchangeAsync(
            new ItemPublicTokenExchangeRequest { PublicToken = publicToken });

        var accountsResponse = await plaidClient.AccountsGetAsync(
            new AccountsGetRequest { AccessToken = exchange.AccessToken });

        var item = new PlaidItem
        {
            UserId = userId,
            PlaidItemId = exchange.ItemId,
            AccessToken = exchange.AccessToken,
            InstitutionName = institutionName,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.PlaidItems.Add(item);
        await db.SaveChangesAsync(ct);

        foreach (var account in accountsResponse.Accounts)
        {
            db.PlaidAccounts.Add(new PlaidAccount
            {
                PlaidItemFk = item.Id,
                PlaidAccountId = account.AccountId,
                Name = account.Name,
                OfficialName = account.OfficialName,
                Mask = account.Mask,
                Type = account.Type.ToString(),
                Subtype = account.Subtype?.ToString(),
                CurrentBalance = account.Balances.Current,
                AvailableBalance = account.Balances.Available,
                Currency = account.Balances.IsoCurrencyCode
            });
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Returns all linked Plaid accounts for a user.
    /// </summary>
    public async Task<List<LinkedAccountView>> GetLinkedAccountsAsync(Guid userId, CancellationToken ct = default)
    {
        return await db.PlaidAccounts
            .Where(a => db.PlaidItems.Any(i => i.Id == a.PlaidItemFk && i.UserId == userId))
            .Select(a => new LinkedAccountView
            {
                Id = a.Id,
                PlaidAccountId = a.PlaidAccountId,
                Name = a.Name,
                OfficialName = a.OfficialName,
                Mask = a.Mask,
                Type = a.Type,
                Subtype = a.Subtype,
                CurrentBalance = a.CurrentBalance,
                AvailableBalance = a.AvailableBalance,
                Currency = a.Currency
            })
            .ToListAsync(ct);
    }

    /// <summary>
    /// Returns whether the user has at least one linked Plaid item.
    /// </summary>
    public async Task<bool> IsLinkedAsync(Guid userId, CancellationToken ct = default)
    {
        return await db.PlaidItems.AnyAsync(i => i.UserId == userId, ct);
    }
}
