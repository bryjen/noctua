using FluentAssertions;
using Going.Plaid;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using SmartFinances.Models.Enums.Identity;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Identity;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Correlation;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Plaid.Parsing;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.Transactions.Enrichment;

namespace SmartFinances.Web.Tests.Services;

/// <summary>
/// End-to-end tests for <see cref="PlaidTransactionSyncService"/>.
/// 
/// These tests verify the full sync pipeline: fetch from Plaid, apply transaction deltas,
/// persist to in-memory database, and create audit records.
/// 
/// Mocks used:
/// - PlaidClient.TransactionsSyncAsync() - Returns mock sync responses
/// - PlaidClientFactory.GetClient() - Returns mock PlaidClient
/// - CategoryService - Real instance (stateless, compile-once lookups)
/// 
/// Database: In-memory EF Core database for fast, isolated testing
/// </summary>
[TestFixture]
public class PlaidTransactionSyncServiceTests
{
    private AppDbContext _context = null!;
    private PlaidTransactionSyncService _service = null!;
    private Mock<PlaidClientFactory> _mockFactory = null!;
    private Mock<PlaidClient> _mockClient = null!;
    private User _testUser = null!;
    private PlaidItem _testItem = null!;
    private PlaidAccount _testAccount = null!;

    [SetUp]
    public void Setup()
    {
        // Create isolated in-memory database
        var dbName = $"TestDb_{Guid.NewGuid()}";
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .EnableSensitiveDataLogging()
            .Options;

        _context = new AppDbContext(options);

        // Create mocks for dependencies
        _mockFactory = new Mock<PlaidClientFactory>(MockBehavior.Strict);
        _mockClient = new Mock<PlaidClient>(MockBehavior.Strict);
        // Setup factory to return mock client
        _mockFactory
            .Setup(f => f.GetClient(It.IsAny<PlaidEnvironment>()))
            .Returns(_mockClient.Object);

        // Seed test data - User inherits from IdentityUser<Guid>
        _testUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "test@example.com",
            UserName = "test@example.com",
            PasswordHash = "hash",
            Provider = AuthProvider.Local,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _testItem = new PlaidItem
        {
            PlaidItemId = "item_test123",
            AccessToken = "access-prod-test123",
            UserId = _testUser.Id,
            Environment = PlaidEnvironment.Production,
            InstitutionName = "Test Bank",
            CreatedAtUtc = DateTime.UtcNow,
            InitialUpdateComplete = true,
            HistoricalUpdateComplete = true
        };

        _context.Users.Add(_testUser);
        _context.PlaidItems.Add(_testItem);
        _context.SaveChanges();

        // Reload item to get DB-generated ID
        _testItem = _context.PlaidItems.First();

        _testAccount = new PlaidAccount
        {
            PlaidItemFk = _testItem.Id,
            PlaidAccountId = "account_test123",
            Name = "Checking Account",
            Type = "depository",
            Subtype = "checking",
            Mask = "4567",
            CurrentBalance = 1000m,
            AvailableBalance = 950m,
            Currency = "USD"
        };

        _context.PlaidAccounts.Add(_testAccount);
        _context.SaveChanges();

        // Create service with mocked dependencies
        var contextFactory = new TestDbContextFactory(() => _context);
        var categoryService = new CategoryService();
        var mapper = new PlaidTransactionMapper(categoryService);
        var webhookOptions = new PlaidWebhookOptions
        {
            TransactionsDaysRequested = 90,
            MutationRetryLimit = 3
        };
        var transactionService = new TransactionService(contextFactory);
        var mockEnrichmentOrchestrator = new Mock<EnrichmentOrchestrator>(MockBehavior.Strict);
        var mockLogger = new Mock<ILogger<PlaidTransactionSyncService>>();
        var mockOperationContext = new Mock<IOperationContext>();
        mockOperationContext.Setup(x => x.BeginOperation(It.IsAny<string>())).Returns(() => new Mock<IDisposable>().Object);

        _service = new PlaidTransactionSyncService(
            _mockFactory.Object,
            contextFactory,
            mapper,
            webhookOptions,
            transactionService,
            mockEnrichmentOrchestrator.Object,
            mockOperationContext.Object,
            mockLogger.Object);
    }

    [TearDown]
    public void TearDown()
    {
        _context?.Dispose();
    }

    /// <summary>
    /// Test: Full sync pipeline fetches transactions from Plaid and persists them to database.
    /// 
    /// Setup: Mock Plaid to return 3 new transactions with no modifications or deletions.
    /// Verify:
    /// - Transactions persisted to database
    /// - PlaidSyncRecord audit entry created with correct counts
    /// - PlaidItem cursor updated for next sync
    /// </summary>
    [Test]
    public async Task SyncItemAsync_FetchesAndPersistsTransactions_CreatesAuditRecord()
    {
        // Arrange
        var sampleTransactions = new[]
        {
            CreatePlaidTransaction("tx_001", "Grocery Store", -50.25m, "2024-01-15"),
            CreatePlaidTransaction("tx_002", "Gas Station", -45.00m, "2024-01-15"),
            CreatePlaidTransaction("tx_003", "Salary Deposit", 2500.00m, "2024-01-14")
        };

        var syncResponse = new TransactionsSyncResponse
        {
            Added = sampleTransactions,
            Modified = new List<Going.Plaid.Entity.Transaction>(),
            Removed = new List<Going.Plaid.Entity.RemovedTransaction>(),
            HasMore = false,
            NextCursor = "cursor_after_sync_123"
        };

        _mockClient
            .Setup(c => c.TransactionsSyncAsync(
                It.Is<TransactionsSyncRequest>(r =>
                    r.AccessToken == _testItem.AccessToken &&
                    r.Cursor == _testItem.Cursor)))
            .ReturnsAsync(syncResponse);

        // Act
        var result = await _service.SyncTransactionsAsync(
            _testUser.Id,
            "Test",
            CancellationToken.None);

        // Assert - Verify returned summary
        result.Should().NotBeNull();
        result.Added.Should().Be(3);
        result.Modified.Should().Be(0);
        result.Removed.Should().Be(0);
        result.TotalFetched.Should().Be(3);
        result.InstitutionName.Should().Be("Test Bank");

        // Verify transactions persisted to database
        var transactions = _context.Transactions.ToList();
        transactions.Should().HaveCount(3);

        var tx1 = transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_001");
        tx1.Should().NotBeNull("tx_001 should be persisted");
        tx1!.Description.Should().Contain("Grocery Store");
        tx1.Amount.Should().Be(-50.25m);
        tx1.PlaidAccountId.Should().Be("account_test123");

        var tx2 = transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_002");
        tx2.Should().NotBeNull("tx_002 should be persisted");
        tx2!.Description.Should().Contain("Gas Station");
        tx2.Amount.Should().Be(-45.00m);

        var tx3 = transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_003");
        tx3.Should().NotBeNull("tx_003 should be persisted");
        tx3!.Description.Should().Contain("Salary Deposit");
        tx3.Amount.Should().Be(2500.00m);

        // Verify audit record created with correct counts
        var syncRecord = _context.PlaidSyncRecords
            .FirstOrDefault(r => r.PlaidItemFk == _testItem.Id);
        syncRecord.Should().NotBeNull("PlaidSyncRecord should be created");
        syncRecord!.Added.Should().Be(3);
        syncRecord.Modified.Should().Be(0);
        syncRecord.Removed.Should().Be(0);
        syncRecord.TotalFetched.Should().Be(3);
        syncRecord.Trigger.Should().Be("Test");
        syncRecord.Cursor.Should().Be("cursor_after_sync_123");
        syncRecord.HasMore.Should().BeFalse();

        // Verify PlaidItem cursor updated for next pagination
        var updatedItem = _context.PlaidItems.First();
        updatedItem.Cursor.Should().Be("cursor_after_sync_123");

        // Verify mock was called once
        _mockClient.Verify(
            c => c.TransactionsSyncAsync(It.IsAny<TransactionsSyncRequest>()),
            Times.Once);
    }

    /// <summary>
    /// Test: Empty sync response creates audit record without persisting transactions.
    /// 
    /// Setup: Mock Plaid returns empty lists (no adds, modifies, or deletes).
    /// Verify:
    /// - No transactions persisted
    /// - PlaidSyncRecord created with all counts = 0
    /// - Cursor still updated
    /// </summary>
    [Test]
    public async Task SyncItemAsync_HandlesEmptySync_NoTransactionsPersisted()
    {
        // Arrange
        var syncResponse = new TransactionsSyncResponse
        {
            Added = new List<Going.Plaid.Entity.Transaction>(),
            Modified = new List<Going.Plaid.Entity.Transaction>(),
            Removed = new List<Going.Plaid.Entity.RemovedTransaction>(),
            HasMore = false,
            NextCursor = "cursor_empty_sync_456"
        };

        _mockClient
            .Setup(c => c.TransactionsSyncAsync(
                It.IsAny<TransactionsSyncRequest>()))
            .ReturnsAsync(syncResponse);

        // Act
        var result = await _service.SyncTransactionsAsync(
            _testUser.Id,
            "Test",
            CancellationToken.None);

        // Assert - Verify returned summary
        result.Should().NotBeNull();
        result.Added.Should().Be(0);
        result.Modified.Should().Be(0);
        result.Removed.Should().Be(0);
        result.TotalFetched.Should().Be(0);

        // Verify no transactions persisted
        var transactions = _context.Transactions.ToList();
        transactions.Should().HaveCount(0);

        // Verify audit record still created
        var syncRecord = _context.PlaidSyncRecords
            .FirstOrDefault(r => r.PlaidItemFk == _testItem.Id);
        syncRecord.Should().NotBeNull("PlaidSyncRecord should be created even for empty sync");
        syncRecord!.Added.Should().Be(0);
        syncRecord.Modified.Should().Be(0);
        syncRecord.Removed.Should().Be(0);
        syncRecord.TotalFetched.Should().Be(0);
        syncRecord.Trigger.Should().Be("Test");

        // Verify PlaidItem cursor updated
        var updatedItem = _context.PlaidItems.First();
        updatedItem.Cursor.Should().Be("cursor_empty_sync_456");
    }

    /// <summary>
    /// Test: Pagination with has_more=true fetches multiple batches until complete.
    /// 
    /// Setup: Mock Plaid to return:
    /// - First call: 2 transactions with has_more=true and cursor="page_1"
    /// - Second call: 1 transaction with has_more=false and cursor="page_2_final"
    /// 
    /// Verify:
    /// - All 3 transactions persisted
    /// - Batch count = 2 (two API calls)
    /// - Final cursor updated
    /// - Correct total counts in audit record
    /// </summary>
    [Test]
    public async Task SyncItemAsync_UpdatesCursorForPagination_ContinuesSyncFromNewCursor()
    {
        // Arrange - First batch response
        var firstBatchTransactions = new[]
        {
            CreatePlaidTransaction("tx_001", "First Batch 1", -25.00m, "2024-01-15"),
            CreatePlaidTransaction("tx_002", "First Batch 2", -30.00m, "2024-01-15")
        };

        var firstSyncResponse = new TransactionsSyncResponse
        {
            Added = firstBatchTransactions,
            Modified = new List<Going.Plaid.Entity.Transaction>(),
            Removed = new List<Going.Plaid.Entity.RemovedTransaction>(),
            HasMore = true,  // More data available
            NextCursor = "cursor_page_1"
        };

        // Second batch response
        var secondBatchTransactions = new[]
        {
            CreatePlaidTransaction("tx_003", "Second Batch 1", -35.00m, "2024-01-14")
        };

        var secondSyncResponse = new TransactionsSyncResponse
        {
            Added = secondBatchTransactions,
            Modified = new List<Going.Plaid.Entity.Transaction>(),
            Removed = new List<Going.Plaid.Entity.RemovedTransaction>(),
            HasMore = false,  // No more data
            NextCursor = "cursor_page_2_final"
        };

        // Setup mock to return first, then second response based on cursor progression
        var callSequence = 0;
        _mockClient
            .Setup(c => c.TransactionsSyncAsync(
                It.IsAny<TransactionsSyncRequest>()))
            .Returns((TransactionsSyncRequest request) =>
            {
                callSequence++;
                if (callSequence == 1)
                {
                    // First call should have no cursor (null or starting cursor)
                    return Task.FromResult(firstSyncResponse);
                }
                else
                {
                    // Second call should have cursor from first response
                    request.Cursor.Should().Be("cursor_page_1");
                    return Task.FromResult(secondSyncResponse);
                }
            });

        // Act
        var result = await _service.SyncTransactionsAsync(
            _testUser.Id,
            "Test",
            CancellationToken.None);

        // Assert - Verify both batches fetched and persisted
        result.Should().NotBeNull();
        result.Added.Should().Be(3);
        result.TotalFetched.Should().Be(3);
        result.BatchCount.Should().Be(2, "Should have made 2 API calls");

        // Verify all transactions persisted
        var transactions = _context.Transactions.ToList();
        transactions.Should().HaveCount(3);

        transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_001")
            .Should().NotBeNull("tx_001 from first batch should be persisted");
        transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_002")
            .Should().NotBeNull("tx_002 from first batch should be persisted");
        transactions.FirstOrDefault(t => t.PlaidTransactionId == "tx_003")
            .Should().NotBeNull("tx_003 from second batch should be persisted");

        // Verify audit record
        var syncRecord = _context.PlaidSyncRecords
            .FirstOrDefault(r => r.PlaidItemFk == _testItem.Id);
        syncRecord.Should().NotBeNull();
        syncRecord!.Added.Should().Be(3);
        syncRecord.BatchCount.Should().Be(2, "Should record 2 batches in audit");
        syncRecord.Cursor.Should().Be("cursor_page_2_final", "Should have final cursor");
        syncRecord.HasMore.Should().BeFalse("Should indicate no more data");

        // Verify PlaidItem cursor updated to final cursor
        var updatedItem = _context.PlaidItems.First();
        updatedItem.Cursor.Should().Be("cursor_page_2_final");

        // Verify mock was called exactly twice (pagination worked correctly)
        _mockClient.Verify(
            c => c.TransactionsSyncAsync(It.IsAny<TransactionsSyncRequest>()),
            Times.Exactly(2));
    }

    #region Test Helpers

    /// <summary>
    /// Creates a mock Plaid transaction for testing.
    /// </summary>
    private static Going.Plaid.Entity.Transaction CreatePlaidTransaction(
        string plaidId,
        string description,
        decimal amount,
        string dateStr)
    {
        var date = DateOnly.Parse(dateStr);
        return new Going.Plaid.Entity.Transaction
        {
            TransactionId = plaidId,
            OriginalDescription = description,
            MerchantName = null,
            Amount = amount,
            Date = date,
            AuthorizedDate = date,
            AccountId = "account_test123",
            Pending = false,
            IsoCurrencyCode = "USD",
            PaymentChannel = null
        };
    }

    /// <summary>
    /// Test implementation of IDbContextFactory for in-memory database isolation.
    /// </summary>
    private sealed class TestDbContextFactory(Func<AppDbContext> contextFactory)
        : IDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext() => contextFactory();

        public async Task<AppDbContext> CreateDbContextAsync(
            CancellationToken cancellationToken = default) =>
            await Task.FromResult(contextFactory());
    }

    #endregion
}
