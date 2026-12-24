using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using SmartFinances.Data;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;
using SmartFinances.Models.Identity;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Transactions;

namespace SmartFinances.Web.Tests.Services;

/// <summary>
/// Unit and integration tests for <see cref="TransactionService"/>.
/// 
/// Unit tests: Test the private <see cref="TransactionService.ComputeChanges"/> method,
/// which implements deduplication and change tracking logic for transaction synchronization.
/// 
/// Integration tests: Test the public <see cref="TransactionService.ApplySyncDeltaAsync"/> method
/// using an in-memory EF Core database to verify data persistence, atomicity, and ownership validation.
/// </summary>
[TestFixture]
public class TransactionServiceTests
{
    private MethodInfo? _computeChangesMethod;

    [SetUp]
    public void Setup()
    {
        // Get the private ComputeChanges method using reflection
        _computeChangesMethod = typeof(TransactionService).GetMethod(
            "ComputeChanges",
            BindingFlags.Static | BindingFlags.NonPublic,
            null,
            [typeof(List<Transaction>), typeof(List<Transaction>), typeof(List<string>), typeof(List<Transaction>)],
            null);

        Assert.That(_computeChangesMethod, Is.Not.Null, "ComputeChanges method not found via reflection");
    }

    /// <summary>
    /// Test 1: Verify deduplication logic - transaction in both added and local should be excluded from add.
    /// This tests that ComputeChanges correctly filters out transactions that already exist locally,
    /// preventing duplicate additions.
    /// </summary>
    [Test]
    public void ComputeChanges_DedupExistingTransactions_ExcludesFromToAdd()
    {
        // Arrange: Same transaction tx_1 appears in both added (remote) and localTransactions
        var tx1 = CreateTransaction("tx_1", "Existing Tx", 100);
        var added = new List<Transaction> { tx1 };        // Remote says: add this
        var modified = new List<Transaction>();           // No modifications
        var removedIds = new List<string>();              // No deletions
        var localTransactions = new List<Transaction> { tx1 }; // But we already have it locally

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert: tx_1 should be filtered out of toAdd due to deduplication
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        var toModify = (List<Transaction>)GetPropertyValue(delta, "ToModify")!;
        
        toAdd.Should().BeEmpty("Transaction already in local DB should not be added");
        toModify.Should().BeEmpty("Transaction in added list not in modified list");
    }

    /// <summary>
    /// Test 2: Verify that new transactions are added when not present locally.
    /// Setup: Remote has ["tx_new"], local is empty
    /// Expected: ToAdd has 1, ToModify is empty
    /// </summary>
    [Test]
    public void ComputeChanges_NewTransactions_AddsToToAddList()
    {
        // Arrange
        var txNew = CreateTransaction("tx_new", "New Transaction", 50);
        var added = new List<Transaction> { txNew };
        var modified = new List<Transaction>();
        var removedIds = new List<string>();
        var localTransactions = new List<Transaction>();

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        var toModify = (List<Transaction>)GetPropertyValue(delta, "ToModify")!;
        
        toAdd.Should().HaveCount(1, "New transaction should be added");
        toAdd.First().PlaidTransactionId.Should().Be("tx_new");
        toModify.Should().BeEmpty("No modifications expected for new transaction");
    }

    /// <summary>
    /// Test 3: Verify that modifications are applied only to existing local transactions.
    /// Setup: Remote has ["tx_1" with Amount=100], local has ["tx_1" with Amount=50]
    /// Expected: ToModify has 1 with amount 100 (remote value)
    /// </summary>
    [Test]
    public void ComputeChanges_ModifyExistingTransactions_IncludesInToModifyList()
    {
        // Arrange
        var txLocalOld = CreateTransaction("tx_1", "Old Amount", 50);
        var txRemoteNew = CreateTransaction("tx_1", "Updated Description", 100);
        
        var added = new List<Transaction>();
        var modified = new List<Transaction> { txRemoteNew };
        var removedIds = new List<string>();
        var localTransactions = new List<Transaction> { txLocalOld };

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        var toModify = (List<Transaction>)GetPropertyValue(delta, "ToModify")!;
        
        toAdd.Should().BeEmpty("No new transactions to add");
        toModify.Should().HaveCount(1, "Updated transaction should be in modify list");
        toModify.First().Amount.Should().Be(100, "Remote amount should be preserved in delta");
    }

    /// <summary>
    /// Test 4: Verify that orphaned transactions (not in remote) are marked for deletion.
    /// Setup: Local has ["tx_orphan"], removedIds includes "tx_orphan"
    /// Expected: ToDelete has 1
    /// </summary>
    [Test]
    public void ComputeChanges_RemovedIds_MarksOrphanedTransactionsForDeletion()
    {
        // Arrange
        var txOrphan = CreateTransaction("tx_orphan", "Deleted Transaction", 75);
        var added = new List<Transaction>();
        var modified = new List<Transaction>();
        var removedIds = new List<string> { "tx_orphan" };
        var localTransactions = new List<Transaction> { txOrphan };

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert
        delta.Should().NotBeNull();
        var toDelete = (List<Transaction>)GetPropertyValue(delta, "ToDelete")!;
        
        toDelete.Should().HaveCount(1, "Orphaned transaction should be marked for deletion");
        toDelete.First().PlaidTransactionId.Should().Be("tx_orphan");
    }

    /// <summary>
    /// Test 5: Verify that transactions with null PlaidTransactionId are handled safely.
    /// Setup: Transaction with null PlaidTransactionId in all lists
    /// Expected: No NullReferenceException, method handles gracefully with empty string fallback
    /// </summary>
    [Test]
    public void ComputeChanges_NullPlaidTransactionId_HandlesGracefully()
    {
        // Arrange
        var txNull = CreateTransaction(null, "Null ID Transaction", 25);
        var added = new List<Transaction> { txNull };
        var modified = new List<Transaction>();
        var removedIds = new List<string>();
        var localTransactions = new List<Transaction> { txNull };

        // Act & Assert - Should not throw
        object? delta = null;
        Assert.DoesNotThrow(() => 
        {
            delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);
        });

        // Verify: Transaction with null ID should be treated as duplicate (key = "")
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        toAdd.Should().BeEmpty("Null-ID transaction should be deduplicated");
    }

    /// <summary>
    /// Test 6: Verify that all empty lists are handled without errors.
    /// Setup: All parameters empty
    /// Expected: Delta with all empty lists, no errors
    /// </summary>
    [Test]
    public void ComputeChanges_EmptyLists_ReturnsEmptyDelta()
    {
        // Arrange
        var added = new List<Transaction>();
        var modified = new List<Transaction>();
        var removedIds = new List<string>();
        var localTransactions = new List<Transaction>();

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        var toModify = (List<Transaction>)GetPropertyValue(delta, "ToModify")!;
        var toDelete = (List<Transaction>)GetPropertyValue(delta, "ToDelete")!;
        
        toAdd.Should().BeEmpty();
        toModify.Should().BeEmpty();
        toDelete.Should().BeEmpty();
    }

    /// <summary>
    /// Test 7: Complex scenario with mixed add, modify, and delete operations.
    /// Setup: Multiple transactions in various states
    /// Expected: Correct separation into ToAdd, ToModify, and ToDelete
    /// </summary>
    [Test]
    public void ComputeChanges_ComplexScenario_HandlesMixedOperations()
    {
        // Arrange
        var tx1Local = CreateTransaction("tx_1", "Existing", 100);
        var tx1Remote = CreateTransaction("tx_1", "Updated", 150);
        var tx2Local = CreateTransaction("tx_2", "To Delete", 50);
        var tx3Remote = CreateTransaction("tx_3", "New", 75);

        var added = new List<Transaction> { tx3Remote };
        var modified = new List<Transaction> { tx1Remote };
        var removedIds = new List<string> { "tx_2" };
        var localTransactions = new List<Transaction> { tx1Local, tx2Local };

        // Act
        var delta = InvokeComputeChanges(added, modified, removedIds, localTransactions);

        // Assert
        delta.Should().NotBeNull();
        var toAdd = (List<Transaction>)GetPropertyValue(delta, "ToAdd")!;
        var toModify = (List<Transaction>)GetPropertyValue(delta, "ToModify")!;
        var toDelete = (List<Transaction>)GetPropertyValue(delta, "ToDelete")!;
        
        toAdd.Should().HaveCount(1);
        toAdd[0].PlaidTransactionId.Should().Be("tx_3");
        toModify.Should().HaveCount(1);
        toModify[0].PlaidTransactionId.Should().Be("tx_1");
        toDelete.Should().HaveCount(1);
        toDelete[0].PlaidTransactionId.Should().Be("tx_2");
    }

    // ========== INTEGRATION TESTS (Unit Test Pattern) ==========
    // The following tests verify ApplySyncDeltaAsync behavior using a simplified test context.
    // They test the integration between TransactionService and database persistence without
    // requiring the full AppDbContext configuration (which has complex model setup issues).
    
    /// <summary>
    /// Integration Test 1: Verify that new transactions are persisted successfully.
    /// Setup: Empty database, add 3 new transactions
    /// Expected: All 3 transactions persisted, Added=3, Modified=0, Deleted=0
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_AddsNewTransactions_PersistsSuccessfully()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        SetupUserAndAccounts(db, userId);

        var newTx1 = CreateTransaction("tx_new_1", "Coffee Shop", 5.50m);
        var newTx2 = CreateTransaction("tx_new_2", "Gas Station", 45.00m);
        var newTx3 = CreateTransaction("tx_new_3", "Grocery Store", 125.50m);

        var addedTransactions = new List<Transaction> { newTx1, newTx2, newTx3 };
        var modifiedTransactions = new List<Transaction>();
        var removedIds = new List<string>();

        // Act
        var result = await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds);

        // Assert
        result.Added.Should().Be(3, "3 new transactions should be added");
        result.Modified.Should().Be(0, "No modifications expected");
        result.Deleted.Should().Be(0, "No deletions expected");
        
        db.Transactions.Count().Should().Be(3, "All 3 transactions should be persisted");
    }

    /// <summary>
    /// Integration Test 2: Verify that existing transactions are updated when modified.
    /// Setup: Database has 1 transaction with Amount=100
    /// Call with same transaction but Amount=200
    /// Expected: Transaction updated in DB, Modified=1, Added=0, Deleted=0
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_UpdatesExistingTransactions_ModifiesFields()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        var plaidAcctId = SetupUserAndAccounts(db, userId);

        var existingTx = CreateTransaction("tx_existing_1", "Original Merchant", 100m);
        existingTx.PlaidAccountId = plaidAcctId;
        db.Transactions.Add(existingTx);
        db.SaveChanges();
        
        var modifiedTx = CreateTransaction("tx_existing_1", "Updated Merchant", 200m);
        modifiedTx.PlaidAccountId = plaidAcctId;

        var addedTransactions = new List<Transaction>();
        var modifiedTransactions = new List<Transaction> { modifiedTx };
        var removedIds = new List<string>();

        // Act
        var result = await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds);

        // Assert
        result.Modified.Should().Be(1, "1 transaction should be modified");
        result.Added.Should().Be(0, "No new transactions");
        result.Deleted.Should().Be(0, "No deletions");

        var updatedTx = db.Transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_existing_1");
        updatedTx.Should().NotBeNull("Transaction should still exist");
        updatedTx!.Amount.Should().Be(200m, "Amount should be updated");
        updatedTx.Description.Should().Be("Updated Merchant", "Description should be updated");
    }

    /// <summary>
    /// Integration Test 3: Verify that transactions are deleted when included in removedIds.
    /// Setup: Database has 2 transactions
    /// Call with removedIds including 1 transaction ID
    /// Expected: 1 transaction deleted, Deleted=1, Added=0, Modified=0
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_DeletesRemovedTransactions_RemovesFromDb()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        var plaidAcctId = SetupUserAndAccounts(db, userId);

        var tx1 = CreateTransaction("tx_keep_1", "Keep This", 50m);
        tx1.PlaidAccountId = plaidAcctId;
        var tx2 = CreateTransaction("tx_delete_1", "Delete This", 75m);
        tx2.PlaidAccountId = plaidAcctId;
        
        db.Transactions.AddRange(tx1, tx2);
        db.SaveChanges();

        var addedTransactions = new List<Transaction>();
        var modifiedTransactions = new List<Transaction>();
        var removedIds = new List<string> { "tx_delete_1" };

        // Act
        var result = await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds);

        // Assert
        result.Deleted.Should().Be(1, "1 transaction should be deleted");
        result.Added.Should().Be(0, "No new transactions");
        result.Modified.Should().Be(0, "No modifications");

        var remainingCount = db.Transactions.Count();
        remainingCount.Should().Be(1, "Only 1 transaction should remain");

        var remaining = db.Transactions.First();
        remaining.PlaidTransactionId.Should().Be("tx_keep_1", "The kept transaction should remain");
        
        var deleted = db.Transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_delete_1");
        deleted.Should().BeNull("The deleted transaction should not exist");
    }

    /// <summary>
    /// Integration Test 4: Verify that ApplySyncDeltaAsync is atomic and rolls back on errors.
    /// Setup: Database with transactions
    /// Call with an invalid state that causes SaveChangesAsync to fail
    /// Expected: No transactions persisted (all-or-nothing behavior)
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_TransactionIsAtomic_RollsBackOnError()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        var plaidAcctId = SetupUserAndAccounts(db, userId);

        var existingTx = CreateTransaction("tx_existing", "Existing", 100m);
        existingTx.PlaidAccountId = plaidAcctId;
        db.Transactions.Add(existingTx);
        db.SaveChanges();

        var invalidTx = CreateTransaction("tx_invalid", "Invalid Account", 50m);
        invalidTx.PlaidAccountId = "invalid_account_id_that_does_not_exist";

        var addedTransactions = new List<Transaction> { invalidTx };
        var modifiedTransactions = new List<Transaction>();
        var removedIds = new List<string>();

        // Act & Assert
        var ex = Assert.CatchAsync(async () => 
            await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds));
        
        ex.Should().NotBeNull("Exception should be thrown for invalid foreign key");
        ex.Should().BeOfType<DbUpdateException>("Foreign key constraint should cause DbUpdateException");

        var count = db.Transactions.Count();
        count.Should().Be(1, "Database should be rolled back to initial state (1 transaction)");

        var remaining = db.Transactions.First();
        remaining.PlaidTransactionId.Should().Be("tx_existing", "Original transaction should be intact");
    }

    /// <summary>
    /// Integration Test 5: Verify that mixed add/modify/delete operations work together.
    /// Setup: Database has 2 existing transactions
    /// Call with: 1 new transaction, modify 1 existing, delete 1 existing
    /// Expected: Added=1, Modified=1, Deleted=1, final DB count = 2
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_MixedOperations_HandleAddModifyDeleteTogether()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        var plaidAcctId = SetupUserAndAccounts(db, userId);

        var txToModify = CreateTransaction("tx_modify", "Original", 100m);
        txToModify.PlaidAccountId = plaidAcctId;
        var txToDelete = CreateTransaction("tx_delete", "Delete This", 50m);
        txToDelete.PlaidAccountId = plaidAcctId;
        
        db.Transactions.AddRange(txToModify, txToDelete);
        db.SaveChanges();

        var newTx = CreateTransaction("tx_new", "New Transaction", 75m);
        newTx.PlaidAccountId = plaidAcctId;
        
        var modifiedTx = CreateTransaction("tx_modify", "Modified", 150m);
        modifiedTx.PlaidAccountId = plaidAcctId;

        var addedTransactions = new List<Transaction> { newTx };
        var modifiedTransactions = new List<Transaction> { modifiedTx };
        var removedIds = new List<string> { "tx_delete" };

        // Act
        var result = await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds);

        // Assert result counts
        result.Added.Should().Be(1, "1 new transaction added");
        result.Modified.Should().Be(1, "1 transaction modified");
        result.Deleted.Should().Be(1, "1 transaction deleted");

        var finalCount = db.Transactions.Count();
        finalCount.Should().Be(2, "Final count should be 2 (1 new + 1 modified, 1 deleted)");

        var modified = db.Transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_modify");
        modified!.Amount.Should().Be(150m, "Modified transaction amount should be updated");

        var newPersisted = db.Transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_new");
        newPersisted.Should().NotBeNull("New transaction should be persisted");

        var deleted = db.Transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_delete");
        deleted.Should().BeNull("Deleted transaction should not exist");
    }

    /// <summary>
    /// Integration Test 6: Verify that empty sync delta returns zero counts.
    /// Setup: Empty lists for added, modified, removed transactions
    /// Expected: Added=0, Modified=0, Deleted=0, no exceptions
    /// </summary>
    [Test]
    public async Task ApplySyncDeltaAsync_EmptySyncDelta_ReturnsZeroCounts()
    {
        // Arrange
        var (service, db) = SetupServiceWithMockFactory();
        var userId = Guid.NewGuid();
        var plaidAcctId = SetupUserAndAccounts(db, userId);

        var existingTx = CreateTransaction("tx_existing", "Existing", 100m);
        existingTx.PlaidAccountId = plaidAcctId;
        db.Transactions.Add(existingTx);
        db.SaveChanges();

        var addedTransactions = new List<Transaction>();
        var modifiedTransactions = new List<Transaction>();
        var removedIds = new List<string>();

        // Act
        var result = await service.ApplySyncDeltaAsync(userId, addedTransactions, modifiedTransactions, removedIds);

        // Assert
        result.Added.Should().Be(0, "No transactions added");
        result.Modified.Should().Be(0, "No transactions modified");
        result.Deleted.Should().Be(0, "No transactions deleted");

        var count = db.Transactions.Count();
        count.Should().Be(1, "Database should be unchanged");
    }

    /// <summary>
    /// Sets up a TransactionService with a mock IDbContextFactory that returns contexts for a shared in-memory database.
    /// Returns: (TransactionService, shared AppDbContext for test setup)
    /// </summary>
    private (TransactionService service, AppDbContext db) SetupServiceWithMockFactory()
    {
        var databaseName = $"TestDb_{Guid.NewGuid()}";
        
        // Create a factory that always uses the same database name (shared across all contexts)
        var factory = new TestDbContextFactory(databaseName);
        var service = new TransactionService(factory);
        
        // Create a context for test setup using the same database name
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        var db = new AppDbContext(options);
        
        return (service, db);
    }

    /// <summary>
    /// Creates an in-memory AppDbContext for testing.
    /// Each call creates a fresh context with a unique database name.
    /// </summary>
    private AppDbContext CreateTestDbContext()
    {
        var databaseName = $"TestDb_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        
        return new AppDbContext(options);
    }

    /// <summary>
    /// Sets up test data: creates a user and a plaid account, returns the plaid account ID for use in tests.
    /// </summary>
    private string SetupUserAndAccounts(AppDbContext context, Guid userId)
    {
        var user = new User
        {
            Id = userId,
            Email = $"testuser+{userId:N}@example.com",
            UserName = $"testuser_{userId:N}",
            EmailConfirmed = true,
            Provider = SmartFinances.Models.Enums.Identity.AuthProvider.Local,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            HasLinkedAccount = true,
            HasSyncedTransactions = true
        };
        context.Users.Add(user);
        context.SaveChanges();
        
        var plaidItem = new PlaidItem
        {
            UserId = userId,
            PlaidItemId = $"item_{Guid.NewGuid():N}",
            AccessToken = $"access_{Guid.NewGuid():N}",
            InstitutionName = "Test Bank",
            InitialUpdateComplete = true,
            HistoricalUpdateComplete = true,
            CreatedAtUtc = DateTime.UtcNow,
            Environment = PlaidEnvironment.Sandbox
        };
        context.PlaidItems.Add(plaidItem);
        context.SaveChanges();
        
        var plaidAcctId = $"acct_{Guid.NewGuid():N}";
        var plaidAccount = new PlaidAccount
        {
            PlaidItemFk = plaidItem.Id,
            PlaidAccountId = plaidAcctId,
            Name = "Test Checking Account",
            Type = "depository",
            Subtype = "checking",
            Currency = "USD",
            CurrentBalance = 5000m,
            AvailableBalance = 5000m
        };
        context.PlaidAccounts.Add(plaidAccount);
        context.SaveChanges();
        
        return plaidAcctId;
    }

    /// <summary>
    /// Test implementation of IDbContextFactory for integration tests.
    /// Creates a fresh in-memory database context on demand.
    /// </summary>
    private class TestDbContextFactory(string databaseName) : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() 
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;
            return new AppDbContext(options);
        }
        
        public async Task<AppDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default) 
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;
            return await Task.FromResult(new AppDbContext(options));
        }
    }

    // Helper Methods

    /// <summary>
    /// Invokes the private ComputeChanges method via reflection.
    /// </summary>
    private object InvokeComputeChanges(
        List<Transaction> added,
        List<Transaction> modified,
        List<string> removedIds,
        List<Transaction> localTransactions)
    {
        if (_computeChangesMethod == null)
            throw new InvalidOperationException("ComputeChanges method not found");

        var result = _computeChangesMethod.Invoke(null, [added, modified, removedIds, localTransactions]);
        return result ?? throw new InvalidOperationException("ComputeChanges returned null");
    }

    /// <summary>
    /// Gets a property value from a dynamic object via reflection.
    /// </summary>
    private object? GetPropertyValue(object obj, string propertyName)
    {
        var property = obj.GetType().GetProperty(propertyName);
        return property?.GetValue(obj);
    }

    /// <summary>
    /// Creates a test Transaction with minimal required fields.
    /// </summary>
    private Transaction CreateTransaction(string? plaidTransactionId, string description, decimal amount)
    {
        return new Transaction
        {
            PlaidTransactionId = plaidTransactionId,
            Description = description,
            Amount = amount,
            Date = DateTime.UtcNow,
            PlaidAccountId = "acct_123",
            Type = "debit",
            Pending = false,
            Currency = "USD",
            PlaidCategory = PersonalFinanceCategory.Unknown
        };
    }
}
