using Going.Plaid;
using Going.Plaid.Entity;
using Going.Plaid.Item;
using Going.Plaid.Link;
using Going.Plaid.Transactions;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Configuration.Options;

namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidDebugFlowService
{
    private readonly PlaidClient _plaidClient;
    private readonly PlaidSyncOptions _plaidSyncOptions;

    public PlaidDebugFlowService(PlaidClient plaidClient, IOptions<PlaidSyncOptions>? plaidSyncOptions = null)
    {
        _plaidClient = plaidClient;
        _plaidSyncOptions = plaidSyncOptions?.Value ?? new PlaidSyncOptions();
    }

    public async Task<string> CreateLinkTokenForDebugAsync(CancellationToken cancellationToken = default)
    {
        var userId = $"debug-{Guid.NewGuid():N}";
        var daysRequested = Math.Clamp(_plaidSyncOptions.TransactionsDaysRequested, 1, 730);
        var webhookUrl = string.IsNullOrWhiteSpace(_plaidSyncOptions.WebhookUrl)
            ? null
            : _plaidSyncOptions.WebhookUrl;

        var response = await _plaidClient.LinkTokenCreateAsync(new LinkTokenCreateRequest
        {
            ClientName = "SmartFinances Debug",
            User = new LinkTokenCreateRequestUser { ClientUserId = userId },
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

    public async Task<PlaidDebugFlowResult> ExchangeAndFetchTransactionsAsync(
        string publicToken,
        CancellationToken cancellationToken = default)
    {
        var exchange = await _plaidClient.ItemPublicTokenExchangeAsync(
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

            var sync = await _plaidClient.TransactionsSyncAsync(
                new TransactionsSyncRequest { AccessToken = accessToken, Cursor = cursor, Count = 100 });

            if (!sync.IsSuccessStatusCode || sync.Error is not null)
            {
                var code = sync.Error?.ErrorCode ?? "unknown_error";
                var message = sync.Error?.ErrorMessage ?? "Unknown Plaid sync error.";
                throw new InvalidOperationException($"Plaid transactions/sync failed [{code}]: {message}");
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
    private static PlaidDebugTransactionRow MapRow(string source, Transaction transaction)
    {
        return new PlaidDebugTransactionRow
        {
            Source = source,
            TransactionId = transaction.TransactionId,
            AccountId = transaction.AccountId,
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
