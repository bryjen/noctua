using Going.Plaid;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Going.Plaid.Transactions;
using Going.Plaid.Sandbox;
using Microsoft.Extensions.Options;
using SmartFinances.Configuration.Options;

namespace SmartFinances.Services.Plaid.Infrastructure;

public sealed class PlaidDebugFlowService(
    PlaidClientFactory plaidClientFactory, 
    IOptions<FullPlaidOptions> fullPlaidOptions)
{
    private string? GetWebhookUrl(PlaidEnvironment environment) => 
        environment == PlaidEnvironment.Sandbox ? fullPlaidOptions.Value.Sandbox.WebhookUrl : fullPlaidOptions.Value.Production.WebhookUrl;

    private PlaidClient GetClient(string? accessToken = null)
    {
        var environment = PlaidEnvironmentExtensions.DetectFromToken(accessToken);
        return plaidClientFactory.GetClient(environment);
    }

    public async Task<bool> FireSandboxWebhookAsync(string accessToken, string webhookCode = "SYNC_UPDATES_AVAILABLE")
    {
        // Try to parse the webhook code to the enum type required by the SDK.
        // It's likely in Going.Plaid.Entity or Going.Plaid.Sandbox.
        if (!Enum.TryParse<SandboxItemFireWebhookRequestWebhookCodeEnum>(webhookCode, ignoreCase: true, out var code))
        {
            code = SandboxItemFireWebhookRequestWebhookCodeEnum.SyncUpdatesAvailable;
        }

        var response = await GetClient(accessToken).SandboxItemFireWebhookAsync(new SandboxItemFireWebhookRequest
        {
            AccessToken = accessToken,
            WebhookCode = code
        });

        return response.WebhookFired;
    }

    public async Task<ItemGetResponse> GetItemAsync(string accessToken)
    {
        return await GetClient(accessToken).ItemGetAsync(new ItemGetRequest
        {
            AccessToken = accessToken
        });
    }

    public async Task<ItemWebhookUpdateResponse> UpdateItemWebhookAsync(string accessToken, string? webhookUrl)
    {
        return await GetClient(accessToken).ItemWebhookUpdateAsync(new ItemWebhookUpdateRequest
        {
            AccessToken = accessToken,
            Webhook = webhookUrl
        });
    }

    public async Task<bool> CreateSandboxTransactionAsync(string accessToken, decimal amount, string description, DateOnly? date = null)
    {
        var targetDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        var response = await GetClient(accessToken).SandboxTransactionsCreateAsync(new SandboxTransactionsCreateRequest
        {
            AccessToken = accessToken,
            Transactions = 
            [
                new CustomSandboxTransaction
                {
                    Amount = amount,
                    Description = description,
                    DateTransacted = targetDate,
                    DatePosted = targetDate
                }
            ]
        });

        return response.IsSuccessStatusCode;
    }

    public async Task<string> CreateLinkTokenForDebugAsync(CancellationToken cancellationToken = default)
    {
        var userId = $"debug-{Guid.NewGuid():N}";
        var daysRequested = Math.Clamp(fullPlaidOptions.Value.Webhook.TransactionsDaysRequested, 1, 730);
        var webhookUrl = GetWebhookUrl(PlaidEnvironment.Sandbox);

        var response = await plaidClientFactory.GetClient(PlaidEnvironment.Sandbox).LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = fullPlaidOptions.Value.ClientName,
            User = new LinkTokenCreateRequestUser { ClientUserId = userId },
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

    public async Task<PlaidDebugFlowResult> ExchangeAndFetchTransactionsAsync(
        string publicToken,
        CancellationToken cancellationToken = default)
    {
        var environment = PlaidEnvironmentExtensions.DetectFromToken(publicToken);
        var client = plaidClientFactory.GetClient(environment);
        var exchange = await client.ItemPublicTokenExchangeAsync(
            new ItemPublicTokenExchangeRequest { PublicToken = publicToken });

        return await ResyncTransactionsAsync(exchange.AccessToken, exchange.ItemId, cursor: null, cancellationToken);
    }

    public async Task<PlaidDebugFlowResult> ResyncTransactionsAsync(
        string accessToken, string itemId, string? cursor,
        CancellationToken cancellationToken = default)
    {
        var hasMore = true;

        var added = new List<PlaidDebugTransactionRow>();
        var modified = new List<PlaidDebugTransactionRow>();
        var removedIds = new List<string>();

        while (hasMore)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sync = await GetClient(accessToken).TransactionsSyncAsync(
                new TransactionsSyncRequest { AccessToken = accessToken, Cursor = cursor, Count = 100 });

            if (!sync.IsSuccessStatusCode || sync.Error is not null)
            {
                var errorCode = sync.Error?.ErrorCode ?? "unknown_error";
                var errorMessage = sync.Error?.ErrorMessage ?? "Unknown Plaid sync error.";
                throw new InvalidOperationException($"Plaid transactions/sync failed [{errorCode}]: {errorMessage}");
            }

            added.AddRange(sync.Added.Select(t => MapRow("added", t)));
            modified.AddRange(sync.Modified.Select(t => MapRow("modified", t)));
            removedIds.AddRange(sync.Removed.Select(r => r.TransactionId));

            cursor = sync.NextCursor;
            hasMore = sync.HasMore;
        }

        return new PlaidDebugFlowResult
        {
            ItemId = itemId,
            AccessToken = accessToken,
            AccessTokenMasked = MaskToken(accessToken),
            Cursor = cursor,
            AddedCount = added.Count,
            ModifiedCount = modified.Count,
            RemovedCount = removedIds.Count,
            Transactions = [.. added, .. modified],
            RemovedTransactionIds = removedIds,
        };
    }

#pragma warning disable CS0612
    private static PlaidDebugTransactionRow MapRow(string sourceType, Transaction transaction)
    {
        return new PlaidDebugTransactionRow
        {
            Source = sourceType,
            TransactionId = transaction.TransactionId ?? string.Empty,
            AccountId = transaction.AccountId ?? string.Empty,
            Name = transaction.OriginalDescription ?? transaction.Name ?? string.Empty,
            Amount = transaction.Amount ?? 0m,
            Pending = transaction.Pending ?? false,
            Date = transaction.Date ?? DateOnly.MinValue,
            Datetime = transaction.Datetime,
            AuthorizedDatetime = transaction.AuthorizedDatetime,
        };
    }
#pragma warning restore CS0612

    private static string MaskToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return "***";

        if (token.Length <= 8)
            return "***";

        return $"{token[..8]}***";
    }
}

public sealed class PlaidDebugFlowResult
{
    public required string ItemId { get; init; }
    public required string AccessToken { get; init; }
    public required string AccessTokenMasked { get; init; }
    public string? Cursor { get; init; }
    public int AddedCount { get; init; }
    public int ModifiedCount { get; init; }
    public int RemovedCount { get; init; }
    public required List<PlaidDebugTransactionRow> Transactions { get; init; }
    public required List<string> RemovedTransactionIds { get; init; }
}

public sealed class PlaidDebugTransactionRow
{
    public required string Source { get; init; }
    public required string TransactionId { get; init; }
    public required string AccountId { get; init; }
    public required string Name { get; init; }
    public decimal Amount { get; init; }
    public bool Pending { get; init; }
    public DateOnly Date { get; init; }
    public DateTimeOffset? Datetime { get; init; }
    public DateTimeOffset? AuthorizedDatetime { get; init; }
}

