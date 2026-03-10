using Going.Plaid;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Transactions;

namespace SmartFinances.Web.Tests.Integration;

[TestFixture]
public class TransactionServiceTests : IntegrationTestBase
{
    private TransactionService _transactionService = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _transactionService = GetService<TransactionService>();
    }

    [Test]
    public async Task GetForDateRangeAsync_WithTransactionsInRange_ShouldReturnFiltered()
    {
        Console.WriteLine("\n=== GetForDateRangeAsync_WithTransactionsInRange_ShouldReturnFiltered ===");
        Console.WriteLine($"Test: Filter transactions by date range");

        // Arrange
        var startDate = new DateOnly(2026, 3, 1);
        var endDate = new DateOnly(2026, 3, 31);
        Console.WriteLine($"Date Range: {startDate} to {endDate}");

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 1),
                Amount = -50,
                Description = "Groceries",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 15),
                Amount = -100,
                Description = "Restaurant",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_RESTAURANT
            },
            new Transaction
            {
                Date = new DateTime(2026, 4, 1),
                Amount = -25,
                Description = "Coffee",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_COFFEE
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _transactionService.GetForDateRangeAsync(startDate, endDate);

        // Assert
        Console.WriteLine($"Expected: 2 results (Restaurant 3/15, Groceries 3/1)");
        Console.WriteLine($"Actual: {result.Count} result(s)");
        foreach (var tx in result)
            Console.WriteLine($"  → {tx.Date:yyyy-MM-dd} | {tx.Description} (${tx.Amount})");

        Assert.That(result, Has.Count.EqualTo(2));
        Assert.That(result.Select(t => t.Description),
            Is.EquivalentTo(new[] { "Restaurant", "Groceries" })); // Newest first
    }

    [Test]
    public async Task GetForDateRangeAsync_WithAccountFilter_ShouldFilterByAccount()
    {
        // Arrange
        var startDate = new DateOnly(2026, 3, 1);
        var endDate = new DateOnly(2026, 3, 31);

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 5),
                Amount = -50,
                Description = "Tx1",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 10),
                Amount = -100,
                Description = "Tx2",
                Type = "Debit",
                SubDescription = "account-2",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _transactionService.GetForDateRangeAsync(startDate, endDate, accountId: "account-1");

        // Assert
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Description, Is.EqualTo("Tx1"));
    }

    [Test]
    public async Task AddAsync_WithNewTransaction_ShouldPersist()
    {
        Console.WriteLine("\n=== AddAsync_WithNewTransaction_ShouldPersist ===");

        // Arrange
        var transaction = new Transaction
        {
            Date = DateTime.UtcNow,
            Amount = -75.50m,
            Description = "Test Transaction",
            Type = "Debit",
            SubDescription = "account-1",
            PlaidPrimaryCategory = PlaidPrimaryCategory.GeneralMerchandise,
            PlaidDetailedCategory = PlaidDetailedCategory.GENERAL_MERCHANDISE_SUPERSTORES
        };
        Console.WriteLine($"Input: New transaction (ID={transaction.Id}, Amount=${transaction.Amount}, Desc='{transaction.Description}')");

        // Act
        await _transactionService.AddAsync(transaction);
        Console.WriteLine($"Added transaction with ID={transaction.Id}");

        // Assert
        var persisted = await DbContext.Transactions.FindAsync(transaction.Id);
        Console.WriteLine($"Expected: Transaction persisted with same ID and values");
        Console.WriteLine($"Actual: Persisted ID={persisted?.Id}, Amount=${persisted?.Amount}, Desc='{persisted?.Description}'");

        Assert.That(persisted, Is.Not.Null);
        Assert.That(persisted.Amount, Is.EqualTo(-75.50m));
        Assert.That(persisted.Description, Is.EqualTo("Test Transaction"));
    }

    [Test]
    public async Task UpdateAsync_WithCategoryChange_ShouldSaveChanges()
    {
        // Arrange
        var transaction = new Transaction
        {
            Date = DateTime.UtcNow,
            Amount = -50,
            Description = "Groceries",
            Category = "FOOD_AND_DRINK",
            Type = "Debit",
            SubDescription = "account-1",
            PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
            PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
        };
        DbContext.Transactions.Add(transaction);
        await DbContext.SaveChangesAsync();

        // Act
        transaction.Category = "TRANSPORTATION";
        transaction.DetailedCategory = "Gas";
        await _transactionService.UpdateAsync(transaction);

        // Assert
        var updated = await DbContext.Transactions.FindAsync(transaction.Id);
        Assert.That(updated, Is.Not.Null);
        Assert.That(updated.Category, Is.EqualTo("TRANSPORTATION"));
        Assert.That(updated.DetailedCategory, Is.EqualTo("Gas"));
    }

    [Test]
    public async Task DeleteAsync_WithExistingTransaction_ShouldRemove()
    {
        Console.WriteLine("\n=== DeleteAsync_WithExistingTransaction_ShouldRemove ===");

        // Arrange
        var transaction = new Transaction
        {
            Date = DateTime.UtcNow,
            Amount = -50,
            Description = "To Delete",
            Type = "Debit",
            SubDescription = "account-1",
            PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
            PlaidDetailedCategory = PlaidDetailedCategory.Unknown
        };
        DbContext.Transactions.Add(transaction);
        await DbContext.SaveChangesAsync();
        var txId = transaction.Id;
        Console.WriteLine($"Created transaction with ID={txId}, Description='{transaction.Description}'");

        // Act
        await _transactionService.DeleteAsync(txId);
        Console.WriteLine($"Deleted transaction with ID={txId}");

        // Assert
        var deleted = await DbContext.Transactions.FindAsync(txId);
        Console.WriteLine($"Expected: Transaction not found (null)");
        Console.WriteLine($"Actual: {(deleted == null ? "Null (success)" : $"Found (ID={deleted.Id})")}");

        Assert.That(deleted, Is.Null);
    }

    [Test]
    public async Task GetCountAsync_ShouldReturnTotalTransactionCount()
    {
        // Arrange
        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = DateTime.UtcNow,
                Description = "Tx1",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            },
            new Transaction
            {
                Date = DateTime.UtcNow,
                Description = "Tx2",
                Type = "Debit",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var count = await _transactionService.GetCountAsync();

        // Assert
        Assert.That(count, Is.EqualTo(2));
    }

    [Test]
    public async Task GetTotalsAsync_ShouldCalculateSpendingAndIncome()
    {
        // Arrange
        var from = new DateOnly(2026, 3, 1);
        var to = new DateOnly(2026, 3, 31);

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 5),
                Amount = -50,
                Type = "Debit",
                Description = "Spending",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 10),
                Amount = 1000,
                Type = "Credit",
                Description = "Income",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Unknown,
                PlaidDetailedCategory = PlaidDetailedCategory.Unknown
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var (spending, income) = await _transactionService.GetTotalsAsync(from: from, to: to);

        // Assert
        Assert.That(spending, Is.EqualTo(50m));
        Assert.That(income, Is.EqualTo(1000m));
    }
}
