using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Tests;

public class PlaidDebugFlowServiceTests
{
    [Test]
    public async Task ExchangeAndFetchTransactionsAsync_ShouldAggregateAllSyncPages()
    {
        var client = new FakePlaidClient
        {
            ExchangeResult = new PlaidExchangeResult("access-sandbox-123456789", "item-123"),
            SyncResponses = new Queue<PlaidSyncResponse>(
            [
                new PlaidSyncResponse
                {
                    Added =
                    [
                        new PlaidTransactionDto
                        {
                            TransactionId = "tx-1",
                            AccountId = "acc-1",
                            Name = "Coffee",
                            Amount = 5.25m,
                            Pending = false,
                            Date = new DateOnly(2026, 3, 1),
                        }
                    ],
                    Modified = [],
                    Removed = [],
                    HasMore = true,
                    NextCursor = "cursor-1",
                    RequestId = "req-1",
                },
                new PlaidSyncResponse
                {
                    Added = [],
                    Modified =
                    [
                        new PlaidTransactionDto
                        {
                            TransactionId = "tx-2",
                            AccountId = "acc-2",
                            Name = "Salary",
                            Amount = 1000m,
                            Pending = false,
                            Date = new DateOnly(2026, 3, 2),
                        }
                    ],
                    Removed =
                    [
                        new PlaidRemovedTransactionDto { TransactionId = "tx-3" }
                    ],
                    HasMore = false,
                    NextCursor = "cursor-2",
                    RequestId = "req-2",
                }
            ])
        };

        var service = new PlaidDebugFlowService(client);

        var result = await service.ExchangeAndFetchTransactionsAsync("public-token-1");

        Assert.That(result.ItemId, Is.EqualTo("item-123"));
        Assert.That(result.AccessTokenMasked, Is.EqualTo("access-s***"));
        Assert.That(result.Cursor, Is.EqualTo("cursor-2"));
        Assert.That(result.AddedCount, Is.EqualTo(1));
        Assert.That(result.ModifiedCount, Is.EqualTo(1));
        Assert.That(result.RemovedCount, Is.EqualTo(1));
        Assert.That(result.Transactions, Has.Count.EqualTo(2));
        Assert.That(result.RemovedTransactionIds, Is.EqualTo(new[] { "tx-3" }));
        Assert.That(client.CursorsSeen, Is.EqualTo(new string?[] { null, "cursor-1" }));
    }

    private sealed class FakePlaidClient : IPlaidClient
    {
        public PlaidExchangeResult ExchangeResult { get; set; } = new("access-sandbox-default", "item-default");
        public Queue<PlaidSyncResponse> SyncResponses { get; set; } = new();
        public List<string?> CursorsSeen { get; } = [];

        public Task<string> CreateLinkTokenAsync(string userId, CancellationToken cancellationToken = default)
            => Task.FromResult("link-sandbox-1");

        public Task<PlaidExchangeResult> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken = default)
            => Task.FromResult(ExchangeResult);

        public Task<PlaidSyncResponse> SyncTransactionsAsync(string accessToken, string? cursor, CancellationToken cancellationToken = default)
        {
            CursorsSeen.Add(cursor);
            return Task.FromResult(SyncResponses.Dequeue());
        }
    }
}
