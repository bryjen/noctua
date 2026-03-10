using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Transactions;

namespace SmartFinances.Web.Tests.Integration;

/// <summary>
/// Tests for TransactionOrchestrator - coordinates multiple service operations.
/// Placeholder - orchestrator methods require exploration of actual implementation.
/// </summary>
[TestFixture]
public class TransactionOrchestratorTests : IntegrationTestBase
{
    private TransactionOrchestrator _orchestrator = null!;
    private TransactionService _transactionService = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _orchestrator = GetService<TransactionOrchestrator>();
        _transactionService = GetService<TransactionService>();
    }

    [Test]
    public async Task Orchestrator_ShouldBeRegistered_AndResolvable()
    {
        Console.WriteLine("\n=== Orchestrator_ShouldBeRegistered_AndResolvable ===");

        // Verify the orchestrator is properly registered and can be resolved
        Console.WriteLine($"Expected: Orchestrator is not null (resolved from DI container)");
        Console.WriteLine($"Actual: Orchestrator is {(_orchestrator == null ? "null" : "resolved")}");

        Assert.That(_orchestrator, Is.Not.Null);
    }

    [Test]
    public async Task TransactionService_CanBeUsedFromOrchestrator_Context()
    {
        Console.WriteLine("\n=== TransactionService_CanBeUsedFromOrchestrator_Context ===");

        // Setup test data
        var transaction = new Transaction
        {
            Date = DateTime.UtcNow,
            Description = "Test",
            Amount = -50,
            Type = "Debit",
            SubDescription = "account-1",
            PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
            PlaidDetailedCategory = PlaidDetailedCategory.Unknown
        };
        Console.WriteLine($"Input: Created transaction (ID={transaction.Id}, Amount=${transaction.Amount}, Desc='{transaction.Description}')");

        // Add via service
        await _transactionService.AddAsync(transaction);
        Console.WriteLine($"Added transaction with ID={transaction.Id}");

        // Retrieve and verify
        var count = await _transactionService.GetCountAsync();
        Console.WriteLine($"Expected: Count = 1 transaction");
        Console.WriteLine($"Actual: Count = {count} transaction(s)");

        Assert.That(count, Is.EqualTo(1));
    }

    [Test]
    public async Task MultipleTransactions_CanBeProcessedTogether()
    {
        Console.WriteLine("\n=== MultipleTransactions_CanBeProcessedTogether ===");

        // Arrange - Create batch of transactions
        var transactions = new[]
        {
            new Transaction
            {
                Date = DateTime.UtcNow,
                Description = "Tx1",
                Amount = -50,
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            },
            new Transaction
            {
                Date = DateTime.UtcNow,
                Description = "Tx2",
                Amount = -75,
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            }
        };
        Console.WriteLine($"Input: 2 transactions (Tx1: $-50, Tx2: $-75)");

        // Act - Add all transactions
        foreach (var tx in transactions)
        {
            await _transactionService.AddAsync(tx);
        }
        Console.WriteLine($"Added {transactions.Length} transactions to database");

        // Assert - Verify all persisted
        var count = await _transactionService.GetCountAsync();
        var total = await DbContext.Transactions.AsQueryable().SumAsync(t => t.Amount);

        Console.WriteLine($"Expected: Count = 2, Total = $-125");
        Console.WriteLine($"Actual: Count = {count}, Total = ${total}");

        Assert.That(count, Is.EqualTo(2));
        Assert.That(total, Is.EqualTo(-125m));
    }
}
