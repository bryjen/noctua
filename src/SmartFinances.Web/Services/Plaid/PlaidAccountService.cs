using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using SmartFinances.Web.Models.Plaid;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Handles Plaid account-linking operations and account-level queries.
/// This service owns link-token creation, public-token exchange, and persisted linked-account lookups.
/// </summary>
public sealed class PlaidAccountService(PlaidClient plaidClient, IDbContextFactory<AppDbContext> dbFactory, IOptions<PlaidSyncOptions> plaidSyncOptions, ILogger<PlaidAccountService> logger)
{
    /// <summary>
    /// Creates a Plaid Link token for the given SmartFinances user.
    /// </summary>
    /// <remarks>
    /// Can't be cancellation token'ed. Assumes full commitment, if requesting for a token, you have to receive it.
    /// </remarks>
    public async Task<string> CreateLinkTokenAsync(Guid userId)
    {
        var daysRequested = Math.Clamp(plaidSyncOptions.Value.TransactionsDaysRequested, 1, 730);
        var webhookUrl = string.IsNullOrWhiteSpace(plaidSyncOptions.Value.WebhookUrl)
            ? null
            : plaidSyncOptions.Value.WebhookUrl;

        var response = await plaidClient.LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = "SmartFinances",
            User = new LinkTokenCreateRequestUser { ClientUserId = userId.ToString() },
            Products = [Products.Transactions],
            CountryCodes = [CountryCode.Us, CountryCode.Ca],
            Language = Language.English,
            Webhook = webhookUrl,
            Transactions = new LinkTokenTransactions
            {
                DaysRequested = daysRequested
            }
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

        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var item = await db.PlaidItems.FirstOrDefaultAsync(i => i.PlaidItemId == exchange.ItemId, ct);
        if (item is null)
        {
            item = new PlaidItem
            {
                UserId = userId,
                PlaidItemId = exchange.ItemId,
                AccessToken = exchange.AccessToken,
                InstitutionName = institutionName,
                CreatedAtUtc = DateTime.UtcNow,
                InitialUpdateComplete = false,
                HistoricalUpdateComplete = false
            };
            db.PlaidItems.Add(item);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            item.AccessToken = exchange.AccessToken;
            if (!string.IsNullOrWhiteSpace(institutionName))
            {
                item.InstitutionName = institutionName;
            }

            await db.SaveChangesAsync(ct);
        }

        foreach (var account in accountsResponse.Accounts)
        {
            var existingAccount = await db.PlaidAccounts
                .FirstOrDefaultAsync(a => a.PlaidAccountId == account.AccountId && a.PlaidItemFk == item.Id, ct);

            if (existingAccount is null)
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
            else
            {
                existingAccount.Name = account.Name;
                existingAccount.OfficialName = account.OfficialName;
                existingAccount.Mask = account.Mask;
                existingAccount.Type = account.Type.ToString();
                existingAccount.Subtype = account.Subtype?.ToString();
                existingAccount.CurrentBalance = account.Balances.Current;
                existingAccount.AvailableBalance = account.Balances.Available;
                existingAccount.Currency = account.Balances.IsoCurrencyCode;
            }
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Returns all linked Plaid accounts for a user.
    /// </summary>
    public async Task<List<LinkedAccountView>> GetLinkedAccountsAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var rows = await db.PlaidAccounts
            .Where(a => db.PlaidItems.Any(i => i.Id == a.PlaidItemFk && i.UserId == userId))
            .Join(db.PlaidItems, a => a.PlaidItemFk, i => i.Id, (a, i) => new LinkedAccountView
            {
                Id = a.Id,
                PlaidItemFk = a.PlaidItemFk,
                InstitutionName = i.InstitutionName,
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

        foreach (var row in rows)
        {
            AccountTypeUtils.TryParseAccountType(row.Type, out var accountType);
            AccountTypeUtils.TryParseAccountSubtype(accountType, row.Subtype, out var accountSubtype);
            row.AccountType = accountType;
            row.AccountSubtype = accountSubtype;
            row.Classification = AccountTypeUtils.Classify(accountType);
        }

        return rows;
    }

    /// <summary>
    /// Archives a Plaid item to DetachedPlaidItems, deletes all associated data,
    /// calls Plaid item/remove to revoke the access token, then deletes the item row.
    /// </summary>
    public async Task DetachItemAsync(int plaidItemFk, Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var item = await db.PlaidItems
            .FirstOrDefaultAsync(i => i.Id == plaidItemFk && i.UserId == userId, ct);

        if (item is null)
            return;

        db.DetachedPlaidItems.Add(new DetachedPlaidItem
        {
            UserId = item.UserId,
            PlaidItemId = item.PlaidItemId,
            AccessToken = item.AccessToken,
            InstitutionName = item.InstitutionName,
            DetachedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);

        var accountIds = await db.PlaidAccounts
            .Where(a => a.PlaidItemFk == item.Id)
            .Select(a => a.PlaidAccountId)
            .ToListAsync(ct);

        if (accountIds.Count > 0)
        {
            await db.Transactions
                .Where(t => t.SubDescription != null && accountIds.Contains(t.SubDescription))
                .ExecuteDeleteAsync(ct);
        }

        await db.PlaidAccounts.Where(a => a.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);
        await db.PlaidSyncRecords.Where(r => r.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);


        logger.LogInformation(
            "Detaching Plaid item. user_id={UserId} plaid_item_fk={PlaidItemFk} plaid_item_id={PlaidItemId} access_token={AccessTokenMasked}",
            userId,
            plaidItemFk,
            item.PlaidItemId,
            MaskSecret(item.AccessToken));
        await plaidClient.ItemRemoveAsync(new ItemRemoveRequest { AccessToken = item.AccessToken });

        db.PlaidItems.Remove(item);
        await db.SaveChangesAsync(ct);
    }


    private static string MaskSecret(string? secret, int prefix = 6, int suffix = 4)
    {
        if (string.IsNullOrEmpty(secret)) return "<null>";
        if (secret.Length <= prefix + suffix) return new string('*', secret.Length);
        return $"{secret[..prefix]}...{secret[^suffix..]}";
    }
    /// <summary>
    /// Returns whether the user has at least one linked Plaid item.
    /// </summary>
    public async Task<bool> IsLinkedAsync(Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.PlaidItems.AnyAsync(i => i.UserId == userId, ct);
    }
}
