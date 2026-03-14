using System.Net.Http;
using System.Text;
using System.Text.Json;
using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Going.Plaid.Sandbox;
using SmartFinances.Web.Models.Plaid;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using Environment = Going.Plaid.Environment;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Handles Plaid account-linking operations and account-level queries.
/// This service owns link-token creation, public-token exchange, and persisted linked-account lookups.
/// </summary>
public sealed class PlaidAccountService(
    PlaidClient plaidClient, 
    IDbContextFactory<AppDbContext> dbFactory, 
    IOptions<PlaidSyncOptions> plaidSyncOptions, 
    IOptions<FullPlaidOptions> fullPlaidOptions,
    IHttpClientFactory httpClientFactory,
    ILogger<PlaidAccountService> logger)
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
    /// Bypasses the Plaid Link flow completely and immediately links a mock sandbox account
    /// with the Transactions product enabled. Automatically invokes LinkAccountAsync.
    /// </summary>
    public async Task LinkSandboxAccountAsync(Guid userId, CancellationToken ct = default)
    {
        var request = new SandboxPublicTokenCreateRequest
        {
            InstitutionId = "ins_109508", // First Platypus Bank
            InitialProducts = [Products.Transactions],
        };

        var response = await plaidClient.SandboxPublicTokenCreateAsync(request);

        // Immediately link using the public token we just minted
        await LinkAccountAsync(response.PublicToken, userId, "First Platypus Bank (Sandbox)", ct);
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
    [Obsolete("Use DetachItemRobustAsync instead. Going.Plaid dictates environment based on app configuration rather than the token itself, leading to cross-environment failures. Furthermore, this method does not double-verify deletion.")]
    public async Task DetachItemAsync(int plaidItemFk, Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var item = await db.PlaidItems
            .FirstOrDefaultAsync(i => i.Id == plaidItemFk && i.UserId == userId, ct);

        if (item is null)
            return;

        logger.LogInformation(
            "Detaching Plaid item. user_id={UserId} plaid_item_fk={PlaidItemFk} plaid_item_id={PlaidItemId} access_token={AccessTokenMasked}",
            userId,
            plaidItemFk,
            item.PlaidItemId,
            MaskSecret(item.AccessToken));

        var removeResponse = await plaidClient.ItemRemoveAsync(new ItemRemoveRequest { AccessToken = item.AccessToken });
        if (!removeResponse.IsSuccessStatusCode && removeResponse.Error?.ErrorCode != "ITEM_NOT_FOUND")
        {
            var msg = $"Failed to remove item from Plaid. Error: {removeResponse.Error?.ErrorCode} - {removeResponse.Error?.ErrorMessage}";
            logger.LogError(msg);
            throw new InvalidOperationException(msg);
        }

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

        db.PlaidItems.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Archives a Plaid item to DetachedPlaidItems, deletes all associated data,
    /// calls Plaid item/remove natively, dynamically routing based on the token's prefix.
    /// Double verifies deletion for absolute certainty before deleting the local row.
    /// </summary>
    public async Task DetachItemRobustAsync(int plaidItemFk, Guid userId, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        var item = await db.PlaidItems
            .FirstOrDefaultAsync(i => i.Id == plaidItemFk && i.UserId == userId, ct);

        if (item is null)
            return;

        logger.LogInformation(
            "Robustly detaching Plaid item. user_id={UserId} plaid_item_fk={PlaidItemFk} plaid_item_id={PlaidItemId} access_token={AccessTokenMasked}",
            userId,
            plaidItemFk,
            item.PlaidItemId,
            MaskSecret(item.AccessToken));

        var baseUrl = item.AccessToken.StartsWith("access-sandbox-") ? "https://sandbox.plaid.com"
            : item.AccessToken.StartsWith("access-development-") ? "https://development.plaid.com"
            : item.AccessToken.StartsWith("access-production-") ? "https://production.plaid.com"
            : fullPlaidOptions.Value.PlaidOptions.Environment == Environment.Sandbox ? "https://sandbox.plaid.com"
            : fullPlaidOptions.Value.PlaidOptions.Environment == Environment.Development ? "https://development.plaid.com"
            : "https://production.plaid.com";

        var secret = item.AccessToken.StartsWith("access-sandbox-") ? fullPlaidOptions.Value.Secrets.Sandbox
            : fullPlaidOptions.Value.Secrets.Production;
        
        using var httpClient = httpClientFactory.CreateClient();
        var requestUri = $"{baseUrl}/item/remove";
        
        var payload = new
        {
            client_id = fullPlaidOptions.Value.PlaidOptions.ClientId,
            secret = secret,
            access_token = item.AccessToken
        };

        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        string summary;
        // Call 1
        var content1 = new StringContent(JsonSerializer.Serialize(payload, jsonOptions), Encoding.UTF8, "application/json");
        var response1 = await httpClient.PostAsync(requestUri, content1, ct);
        
        var responseBody1 = await response1.Content.ReadAsStringAsync(ct);
        var res1 = JsonSerializer.Deserialize<JsonElement>(responseBody1);

        if (!response1.IsSuccessStatusCode)
        {
            var errorCode = res1.TryGetProperty("error_code", out var ec) ? ec.GetString() : null;
            if (errorCode != "ITEM_NOT_FOUND")
            {
                var msg = $"[Call 1] Failed to remove item from Plaid natively. Error: {errorCode} - {responseBody1}";
                logger.LogError(msg);
                throw new InvalidOperationException(msg);
            }
            summary = "400 after 1 call, already deleted";
            logger.LogInformation("Item was already detached on Plaid (ITEM_NOT_FOUND). Proceeding with local deletion.");
        }
        else
        {
            // Call 1 succeeded. Now double-verify with Call 2.
            logger.LogInformation("First removal call succeeded. Verifying item is actually gone...");
            var content2 = new StringContent(JsonSerializer.Serialize(payload, jsonOptions), Encoding.UTF8, "application/json");
            var response2 = await httpClient.PostAsync(requestUri, content2, ct);
            var responseBody2 = await response2.Content.ReadAsStringAsync(ct);
            var res2 = JsonSerializer.Deserialize<JsonElement>(responseBody2);

            var errorCode2 = res2.TryGetProperty("error_code", out var ec2) ? ec2.GetString() : null;
            if (response2.IsSuccessStatusCode || errorCode2 != "ITEM_NOT_FOUND")
            {
                var msg = $"[Call 2] Double-verification failed. Expected ITEM_NOT_FOUND but got {(int)response2.StatusCode} - {responseBody2}. Aborting local detach.";
                logger.LogError(msg);
                throw new InvalidOperationException(msg);
            }
            summary = "400 after 2 calls, deleted";
            logger.LogInformation("Double-verification passed (ITEM_NOT_FOUND returned on second call). Proceeding with local deletion.");
        }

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
                .Where(t => accountIds.Contains(t.SubDescription))
                .ExecuteDeleteAsync(ct);
        }

        await db.PlaidAccounts.Where(a => a.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);
        await db.PlaidSyncRecords.Where(r => r.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);

        db.PlaidItems.Remove(item);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Plaid detachment summary: {Summary}", summary);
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
