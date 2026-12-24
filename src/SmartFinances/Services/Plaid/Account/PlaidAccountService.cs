using System.Net.Http;
using System.Text;
using System.Text.Json;
using Going.Plaid;
using Going.Plaid.Accounts;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Going.Plaid.Sandbox;
using SmartFinances.Models.Plaid;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Plaid.Parsing;
using SmartFinances.Models.Enums.Plaid;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using Environment = Going.Plaid.Environment;
using PlaidAccountType = SmartFinances.Models.Enums.Plaid.AccountType;
using PlaidAccountSubtype = SmartFinances.Models.Enums.Plaid.AccountSubtype;

namespace SmartFinances.Services.Plaid.Account;

/// <summary>
/// View model representing a linked Plaid account as displayed in UI account lists.
/// </summary>
public sealed class LinkedAccountView
{
    public int Id { get; set; }
    public int PlaidItemFk { get; set; }
    public string? InstitutionName { get; set; }
    public required string PlaidAccountId { get; set; }
    public required string Name { get; set; }
    public string? OfficialName { get; set; }
    public string? Mask { get; set; }
    public required string Type { get; set; }
    public string? Subtype { get; set; }
    public PlaidAccountType AccountType { get; set; }
    public PlaidAccountSubtype AccountSubtype { get; set; }
    public NetClassification Classification { get; set; }
    public decimal? CurrentBalance { get; set; }
    public decimal? AvailableBalance { get; set; }
    public string? Currency { get; set; }
}

/// <summary>
/// Handles Plaid account-linking operations and account-level queries.
/// This service owns link-token creation, public-token exchange, and persisted linked-account lookups.
/// </summary>
public sealed class PlaidAccountService(
    PlaidClientFactory plaidClientFactory, 
    IDbContextFactory<AppDbContext> dbFactory, 
    IOptions<FullPlaidOptions> fullPlaidOptions,
    IHttpClientFactory httpClientFactory,
    ILogger<PlaidAccountService> logger)
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private string? GetWebhookUrl(PlaidEnvironment environment) => 
        environment == PlaidEnvironment.Sandbox ? fullPlaidOptions.Value.Sandbox.WebhookUrl : fullPlaidOptions.Value.Production.WebhookUrl;

    /// <summary>
    /// Creates a Plaid Link token for the given SmartFinances user.
    /// </summary>
    /// <remarks>
    /// Can't be cancellation token'ed. Assumes full commitment, if requesting for a token, you have to receive it.
    /// </remarks>
    public async Task<string> CreateLinkTokenAsync(Guid userId)
    {
        var daysRequested = Math.Clamp(fullPlaidOptions.Value.Webhook.TransactionsDaysRequested, 1, 730);
        var webhookUrl = GetWebhookUrl(PlaidEnvironment.Production);

        // Defaulting to production for link token creation
        var client = plaidClientFactory.GetClient(PlaidEnvironment.Production);
        var response = await client.LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = fullPlaidOptions.Value.ClientName,
            User = new LinkTokenCreateRequestUser { ClientUserId = userId.ToString() },
            Products = [Products.Transactions],
            CountryCodes = fullPlaidOptions.Value.CountryCodes.Select(c => Enum.Parse<CountryCode>(c, true)).ToArray(),
            Language = Enum.Parse<Language>(fullPlaidOptions.Value.Language, true),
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
            Options = new SandboxPublicTokenCreateRequestOptions
            {
                Webhook = GetWebhookUrl(PlaidEnvironment.Sandbox),
                OverrideUsername = "user_transactions_dynamic"
            }
        };

        var client = plaidClientFactory.GetClient(PlaidEnvironment.Sandbox);
        var response = await client.SandboxPublicTokenCreateAsync(request);

        // Immediately link using the public token we just minted
        await LinkAccountAsync(response.PublicToken, userId, "First Platypus Bank (Sandbox)", ct);
    }

    /// <summary>
    /// Exchanges a Plaid public token, creates a persisted Plaid item row,
    /// and stores all linked accounts returned by Plaid.
    /// </summary>
    public async Task LinkAccountAsync(string publicToken, Guid userId, string? institutionName = null, CancellationToken ct = default)
    {
        var environment = PlaidEnvironmentExtensions.DetectFromToken(publicToken);
        var client = plaidClientFactory.GetClient(environment);

        var exchange = await client.ItemPublicTokenExchangeAsync(
            new ItemPublicTokenExchangeRequest { PublicToken = publicToken });

        if (!exchange.IsSuccessStatusCode)
        {
            var msg = $"Plaid public token exchange failed: {exchange.Error?.ErrorCode} - {exchange.Error?.ErrorMessage}";
            logger.LogError(msg);
            throw new InvalidOperationException(msg);
        }

        var accountsResponse = await client.AccountsGetAsync(
            new AccountsGetRequest { AccessToken = exchange.AccessToken });

        if (!accountsResponse.IsSuccessStatusCode)
        {
            var msg = $"Plaid accounts fetch failed: {accountsResponse.Error?.ErrorCode} - {accountsResponse.Error?.ErrorMessage}";
            logger.LogError(msg);
            throw new InvalidOperationException(msg);
        }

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
                HistoricalUpdateComplete = false,
                Environment = environment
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
            AccountTypeParser.TryParseAccountType(row.Type, out var accountType);
            AccountTypeParser.TryParseAccountSubtype(accountType, row.Subtype, out var accountSubtype);
            row.AccountType = accountType;
            row.AccountSubtype = accountSubtype;
            row.Classification = AccountTypeParser.Classify(accountType);
        }

        return rows;
    }

    /// <summary>
    /// Archives a Plaid item to DetachedPlaidItems, deletes all associated data,
    /// calls Plaid item/remove natively, dynamically routing based on the token's prefix.
    /// Double verifies deletion for absolute certainty before deleting the local row.
    /// </summary>
    /// <summary>
    /// Archives a Plaid item to DetachedPlaidItems, deletes all associated data,
    /// calls Plaid item/remove natively via the correct client.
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
            "Robustly detaching Plaid item. user_id={UserId} plaid_item_fk={PlaidItemFk} plaid_item_id={PlaidItemId} environment={Environment}",
            userId,
            plaidItemFk,
            item.PlaidItemId,
            item.Environment);

        var client = plaidClientFactory.GetClient(item.Environment);

        // Call 1
        var response1 = await client.ItemRemoveAsync(new ItemRemoveRequest { AccessToken = item.AccessToken });
        string summary;

        if (!response1.IsSuccessStatusCode)
        {
            if (response1.Error?.ErrorCode != "ITEM_NOT_FOUND")
            {
                var msg = $"[Call 1] Failed to remove item from Plaid natively. Error: {response1.Error?.ErrorCode} - {response1.Error?.ErrorMessage}";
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
            var response2 = await client.ItemRemoveAsync(new ItemRemoveRequest { AccessToken = item.AccessToken });

            if (response2.IsSuccessStatusCode || response2.Error?.ErrorCode != "ITEM_NOT_FOUND")
            {
                var msg = $"[Call 2] Double-verification failed. Expected ITEM_NOT_FOUND but got {response2.Error?.ErrorCode ?? "Success"}. Aborting local detach.";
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
            DetachedAtUtc = DateTime.UtcNow,
            Environment = item.Environment
        });
        await db.SaveChangesAsync(ct);

        var accountIds = await db.PlaidAccounts
            .Where(a => a.PlaidItemFk == item.Id)
            .Select(a => a.PlaidAccountId)
            .ToListAsync(ct);

        if (accountIds.Count > 0)
        {
            await db.Transactions
                .Where(t => accountIds.Contains(t.PlaidAccountId))
                .ExecuteDeleteAsync(ct);
        }

        await db.PlaidAccounts.Where(a => a.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);
        await db.PlaidSyncRecords.Where(r => r.PlaidItemFk == item.Id).ExecuteDeleteAsync(ct);

        db.PlaidItems.Remove(item);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Plaid detachment summary: {Summary}", summary);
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
