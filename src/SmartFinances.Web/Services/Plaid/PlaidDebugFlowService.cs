namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidDebugFlowService(IPlaidClient plaidClient)
{
    private readonly IPlaidClient _plaidClient = plaidClient;

    public Task<string> CreateLinkTokenForDebugAsync(CancellationToken cancellationToken = default)
    {
        var userId = $"debug-{Guid.NewGuid():N}";
        return _plaidClient.CreateLinkTokenAsync(userId, cancellationToken);
    }

    public async Task<PlaidDebugFlowResult> ExchangeAndFetchTransactionsAsync(
        string publicToken,
        CancellationToken cancellationToken = default)
    {
        var exchange = await _plaidClient.ExchangePublicTokenAsync(publicToken, cancellationToken);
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

            var sync = await _plaidClient.SyncTransactionsAsync(accessToken, cursor, cancellationToken);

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

    private static PlaidDebugTransactionRow MapRow(string source, PlaidTransactionDto transaction)
    {
        return new PlaidDebugTransactionRow
        {
            Source = source,
            TransactionId = transaction.TransactionId,
            AccountId = transaction.AccountId,
            Name = transaction.Name,
            Amount = transaction.Amount,
            Pending = transaction.Pending,
            Date = transaction.Date,
            DateTime = transaction.DateTime,
            AuthorizedDateTime = transaction.AuthorizedDateTime,
        };
    }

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
    public DateTime? DateTime { get; init; }
    public DateTime? AuthorizedDateTime { get; init; }
}
