using System.Net;
using System.Text;
using Going.Plaid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Tests;

public class PlaidDebugFlowServiceTests
{
    [Test]
    public async Task ExchangeAndFetchTransactionsAsync_ShouldAggregateAllSyncPages()
    {
        var responses = new Queue<string>(
        [
            // ItemPublicTokenExchange
            """{"access_token":"access-sandbox-123456789","item_id":"item-123","request_id":"req-0"}""",
            // TransactionsSync page 1 (has_more=true)
            """{"added":[{"transaction_id":"tx-1","account_id":"acc-1","name":"Coffee","amount":5.25,"pending":false,"date":"2026-03-01","merchant_name":null,"personal_finance_category":null,"datetime":null,"authorized_datetime":null}],"modified":[],"removed":[],"has_more":true,"next_cursor":"cursor-1","request_id":"req-1"}""",
            // TransactionsSync page 2 (has_more=false)
            """{"added":[],"modified":[{"transaction_id":"tx-2","account_id":"acc-2","name":"Salary","amount":1000.0,"pending":false,"date":"2026-03-02","merchant_name":null,"personal_finance_category":null,"datetime":null,"authorized_datetime":null}],"removed":[{"transaction_id":"tx-3"}],"has_more":false,"next_cursor":"cursor-2","request_id":"req-2"}""",
        ]);

        var client = CreateClient(responses);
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
    }

    private static PlaidClient CreateClient(Queue<string> responses)
    {
        var handler = new QueuedHttpMessageHandler(responses);
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new PlaidOptions
        {
            ClientId = "test-client-id",
            Secret = "test-secret",
            Environment = Going.Plaid.Environment.Sandbox,
        });
        var factory = new TestHttpClientFactory(httpClient);
        return new PlaidClient(options, factory);
    }

    private sealed class TestHttpClientFactory(HttpClient httpClient) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => httpClient;
    }

    private sealed class QueuedHttpMessageHandler(Queue<string> responses) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = responses.Dequeue();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
