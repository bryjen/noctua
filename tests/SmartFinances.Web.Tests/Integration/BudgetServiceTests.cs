using Going.Plaid;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services;

namespace SmartFinances.Web.Tests.Integration;

[TestFixture]
public class BudgetServiceTests : IntegrationTestBase
{
    private BudgetService _budgetService = null!;

    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        _budgetService = GetService<BudgetService>();
    }

    [Test]
    public async Task GetCategorySpendAsync_WithTransactions_ShouldGroupByCategory()
    {
        Console.WriteLine("\n=== GetCategorySpendAsync_WithTransactions_ShouldGroupByCategory ===");

        // Arrange
        var month = 3;
        var year = 2026;
        Console.WriteLine($"Period: {year}-{month:D2}");

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 5),
                Amount = -50,
                Category = "Food and Drink",
                Type = "Debit",
                Description = "Groceries",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 10),
                Amount = -30,
                Category = "Food and Drink",
                Type = "Debit",
                Description = "Restaurant",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_RESTAURANT
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 15),
                Amount = -100,
                Category = "Transportation",
                Type = "Debit",
                Description = "Gas",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.Transportation,
                PlaidDetailedCategory = PlaidDetailedCategory.TRANSPORTATION_TAXIS_AND_RIDE_SHARES
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _budgetService.GetCategorySpendAsync(month, year);

        // Assert
        Console.WriteLine($"Expected: 2 categories (Food and Drink: $80/2 txns, Transportation: $100/1 txn)");
        Console.WriteLine($"Actual: {result.Count} categories");
        foreach (var cat in result)
            Console.WriteLine($"  → {cat.Category}: ${cat.Spent} ({cat.TransactionCount} txns)");

        Assert.That(result, Has.Count.EqualTo(2));
        var foodSpend = result.FirstOrDefault(c => c.Category == "Food and Drink");
        var transportSpend = result.FirstOrDefault(c => c.Category == "Transportation");

        Assert.That(foodSpend, Is.Not.Null);
        Assert.That(foodSpend!.Spent, Is.EqualTo(80m));
        Assert.That(foodSpend.TransactionCount, Is.EqualTo(2));

        Assert.That(transportSpend, Is.Not.Null);
        Assert.That(transportSpend!.Spent, Is.EqualTo(100m));
        Assert.That(transportSpend.TransactionCount, Is.EqualTo(1));
    }

    [Test]
    public async Task GetSubcategorySpendAsync_WithTransactions_ShouldGroupBySubcategory()
    {
        Console.WriteLine("\n=== GetSubcategorySpendAsync_WithTransactions_ShouldGroupBySubcategory ===");

        // Arrange
        var month = 3;
        var year = 2026;
        Console.WriteLine($"Period: {year}-{month:D2}");
        Console.WriteLine($"Category: Food and Drink");

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 5),
                Amount = -50,
                Category = "Food and Drink",
                DetailedCategory = "Groceries",
                Type = "Debit",
                Description = "Whole Foods",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 10),
                Amount = -30,
                Category = "Food and Drink",
                DetailedCategory = "Restaurants",
                Type = "Debit",
                Description = "Local Restaurant",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_RESTAURANT
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 12),
                Amount = -25,
                Category = "Food and Drink",
                DetailedCategory = "Groceries",
                Type = "Debit",
                Description = "Trader Joe's",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
            }
        );
        await DbContext.SaveChangesAsync();

        // Act
        var result = await _budgetService.GetSubcategorySpendAsync(month, year, "Food and Drink");

        // Assert
        Console.WriteLine($"Expected: 2 subcategories (Groceries: $75/2 txns, Restaurants: $30/1 txn)");
        Console.WriteLine($"Actual: {result.Count} subcategories");
        foreach (var sub in result)
            Console.WriteLine($"  → {sub.Subcategory}: ${sub.Spent} ({sub.TransactionCount} txns)");

        Assert.That(result, Has.Count.EqualTo(2));
        var groceries = result.FirstOrDefault(s => s.Subcategory == "Groceries");
        var restaurants = result.FirstOrDefault(s => s.Subcategory == "Restaurants");

        Assert.That(groceries, Is.Not.Null);
        Assert.That(groceries!.Spent, Is.EqualTo(75m));
        Assert.That(groceries.TransactionCount, Is.EqualTo(2));

        Assert.That(restaurants, Is.Not.Null);
        Assert.That(restaurants!.Spent, Is.EqualTo(30m));
        Assert.That(restaurants.TransactionCount, Is.EqualTo(1));
    }

    [Test]
    public void GetMonthRange_WithValidMonth_ShouldReturnCorrectDateRange()
    {
        Console.WriteLine("\n=== GetMonthRange_WithValidMonth_ShouldReturnCorrectDateRange ===");

        // Arrange
        int month = 3;
        int year = 2026;
        Console.WriteLine($"Input: Month={month}, Year={year}");

        // Act
        var result = _budgetService.GetMonthRange(month, year);

        // Assert
        Console.WriteLine($"Expected: Month=3, Year=2026, Start=2026-03-01, End=2026-03-31");
        Console.WriteLine($"Actual: Month={result.Month}, Year={result.Year}, Start={result.Start}, End={result.End}");

        Assert.That(result.Month, Is.EqualTo(3));
        Assert.That(result.Year, Is.EqualTo(2026));
        Assert.That(result.Start, Is.EqualTo(new DateOnly(2026, 3, 1)));
        Assert.That(result.End, Is.EqualTo(new DateOnly(2026, 3, 31)));
    }

    [Test]
    public async Task GetCategorySpendAsync_WithAccountFilter_ShouldFilterByAccount()
    {
        Console.WriteLine("\n=== GetCategorySpendAsync_WithAccountFilter_ShouldFilterByAccount ===");

        // Arrange
        var month = 3;
        var year = 2026;
        Console.WriteLine($"Period: {year}-{month:D2}");
        Console.WriteLine($"Account Filter: account-1");

        DbContext.Transactions.AddRange(
            new Transaction
            {
                Date = new DateTime(2026, 3, 5),
                Amount = -50,
                Category = "Food",
                Type = "Debit",
                Description = "Tx1",
                SubDescription = "account-1",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES
            },
            new Transaction
            {
                Date = new DateTime(2026, 3, 10),
                Amount = -100,
                Category = "Food",
                Type = "Debit",
                Description = "Tx2",
                SubDescription = "account-2",
                PlaidPrimaryCategory = PlaidPrimaryCategory.FoodAndDrink,
                PlaidDetailedCategory = PlaidDetailedCategory.FOOD_AND_DRINK_RESTAURANT
            }
        );
        await DbContext.SaveChangesAsync();
        Console.WriteLine($"Input: 2 Food transactions ($-50 on account-1, $-100 on account-2)");

        // Act
        var result = await _budgetService.GetCategorySpendAsync(month, year, accountId: "account-1");

        // Assert
        Console.WriteLine($"Expected: 1 category with $50 spend (account-1 only)");
        Console.WriteLine($"Actual: {result.Count} category/categories with ${result.FirstOrDefault()?.Spent ?? 0}m spend");

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Spent, Is.EqualTo(50m));
    }

    [Test]
    public void GetMonthRange_WithInvalidMonth_ShouldThrow()
    {
        Console.WriteLine("\n=== GetMonthRange_WithInvalidMonth_ShouldThrow ===");

        // Act & Assert - Test month=13 (too high)
        Console.WriteLine($"Test 1: Month=13, Year=2026 (out of range)");
        Console.WriteLine($"Expected: ArgumentOutOfRangeException thrown");
        var ex1 = Assert.Throws<ArgumentOutOfRangeException>(() => _budgetService.GetMonthRange(13, 2026));
        Console.WriteLine($"Actual: ArgumentOutOfRangeException thrown (message: {ex1?.Message})");

        // Test month=0 (too low)
        Console.WriteLine($"Test 2: Month=0, Year=2026 (out of range)");
        Console.WriteLine($"Expected: ArgumentOutOfRangeException thrown");
        var ex2 = Assert.Throws<ArgumentOutOfRangeException>(() => _budgetService.GetMonthRange(0, 2026));
        Console.WriteLine($"Actual: ArgumentOutOfRangeException thrown (message: {ex2?.Message})");
    }
}
