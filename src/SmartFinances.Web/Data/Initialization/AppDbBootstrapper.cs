using Microsoft.EntityFrameworkCore;
using SmartFinances.Data;

namespace SmartFinances.Web.Data.Initialization;

public static class AppDbBootstrapper
{
    public static void EnsureTransactionSchema(AppDbContext db)
    {
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Merchant TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Category TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN PlaidPrimaryCategory TEXT NOT NULL DEFAULT 'Unknown';"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN RawPrimaryCategory TEXT NULL;"); } catch { /* already exists */ }

        try { db.Database.ExecuteSqlRaw("UPDATE Transactions SET Amount = -ABS(Amount), Type = 'Inflow' WHERE Type = 'Credit';"); } catch { /* legacy data already migrated */ }
        try { db.Database.ExecuteSqlRaw("UPDATE Transactions SET Amount = ABS(Amount), Type = 'Outflow' WHERE Type = 'Debit';"); } catch { /* legacy data already migrated */ }
    }

    public static void EnsurePlaidSchema(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER NOT NULL CONSTRAINT PK_Users PRIMARY KEY AUTOINCREMENT,
                CreatedAtUtc TEXT NOT NULL
            );
            """);

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS PlaidItems (
                Id INTEGER NOT NULL CONSTRAINT PK_PlaidItems PRIMARY KEY AUTOINCREMENT,
                UserId INTEGER NOT NULL,
                PlaidItemId TEXT NOT NULL,
                AccessToken TEXT NOT NULL,
                Cursor TEXT NULL,
                CreatedAtUtc TEXT NOT NULL,
                CONSTRAINT FK_PlaidItems_Users_UserId FOREIGN KEY (UserId) REFERENCES Users (Id) ON DELETE CASCADE
            );
            """);

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS PlaidAccounts (
                Id INTEGER NOT NULL CONSTRAINT PK_PlaidAccounts PRIMARY KEY AUTOINCREMENT,
                PlaidItemFk INTEGER NOT NULL,
                PlaidAccountId TEXT NOT NULL,
                Name TEXT NOT NULL,
                OfficialName TEXT NULL,
                Mask TEXT NULL,
                Type TEXT NOT NULL,
                Subtype TEXT NULL,
                CurrentBalance REAL NULL,
                AvailableBalance REAL NULL,
                Currency TEXT NULL,
                CONSTRAINT FK_PlaidAccounts_PlaidItems_PlaidItemFk FOREIGN KEY (PlaidItemFk) REFERENCES PlaidItems (Id) ON DELETE CASCADE
            );
            """);

        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidItems_UserId ON PlaidItems (UserId);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidAccounts_PlaidItemFk ON PlaidAccounts (PlaidItemFk);");
    }

    public static void EnsureSyncHistorySchema(AppDbContext db)
    {
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidItems ADD COLUMN InstitutionName TEXT;"); } catch { /* already exists */ }

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS PlaidSyncRecords (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                PlaidItemFk INTEGER NOT NULL REFERENCES PlaidItems(Id),
                SyncedAt TEXT NOT NULL,
                FetchRangeStart TEXT,
                FetchRangeEnd TEXT,
                Added INTEGER NOT NULL DEFAULT 0,
                Modified INTEGER NOT NULL DEFAULT 0,
                Removed INTEGER NOT NULL DEFAULT 0
            );
            """);

        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidSyncRecords_PlaidItemFk ON PlaidSyncRecords(PlaidItemFk);");
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN TotalFetched INTEGER NOT NULL DEFAULT 0;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN BatchCount INTEGER NOT NULL DEFAULT 0;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN HasMore INTEGER NOT NULL DEFAULT 0;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN Cursor TEXT;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN Trigger TEXT;"); } catch { /* already exists */ }
    }

    public static void EnsureEnrichmentSchema(AppDbContext db)
    {
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Pending INTEGER NOT NULL DEFAULT 0;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN AuthorizedDate TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN PaymentChannel TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Currency TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN DetailedCategory TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN PlaidDetailedCategory TEXT NOT NULL DEFAULT 'Unknown';"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN RawDetailedCategory TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN ConfidenceLevel TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN LogoUrl TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Website TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN MerchantNameClean TEXT NULL;"); } catch { /* already exists */ }

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS TransactionEnrichment (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TransactionId INTEGER NOT NULL UNIQUE REFERENCES Transactions(Id) ON DELETE CASCADE,
                Notes TEXT NULL,
                Tags TEXT NULL,
                BudgetCategory TEXT NULL,
                IsRecurring INTEGER NOT NULL DEFAULT 0,
                RecurringFrequency TEXT NULL,
                IsIgnored INTEGER NOT NULL DEFAULT 0,
                ExcludeFromBudget INTEGER NOT NULL DEFAULT 0,
                LinkedGoalId INTEGER NULL,
                EnrichedAt TEXT NULL,
                EnrichmentSource TEXT NULL,
                UserOverride INTEGER NOT NULL DEFAULT 0
            );
            """);
    }

    public static void EnsureRecurringSchema(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS PlaidRecurringSnapshots (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                UserId TEXT NOT NULL,
                PlaidItemFk INTEGER NOT NULL REFERENCES PlaidItems(Id),
                Environment TEXT NOT NULL,
                FetchedAt TEXT NOT NULL,
                UpdatedDatetime TEXT NULL,
                RequestId TEXT NULL,
                RawResponseJson TEXT NULL,
                ErrorMessage TEXT NULL
            );
            """);

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS PlaidRecurringStreams (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SnapshotFk INTEGER NOT NULL REFERENCES PlaidRecurringSnapshots(Id),
                PlaidItemFk INTEGER NOT NULL REFERENCES PlaidItems(Id),
                Direction TEXT NOT NULL,
                StreamId TEXT NOT NULL,
                AccountId TEXT NULL,
                Description TEXT NULL,
                MerchantName TEXT NULL,
                Category TEXT NULL,
                CategoryId TEXT NULL,
                FirstDate TEXT NOT NULL,
                LastDate TEXT NOT NULL,
                PredictedNextDate TEXT NULL,
                Frequency TEXT NULL,
                TransactionIdsJson TEXT NULL,
                AverageAmount REAL NULL,
                AverageIsoCurrencyCode TEXT NULL,
                AverageUnofficialCurrencyCode TEXT NULL,
                LastAmount REAL NULL,
                LastIsoCurrencyCode TEXT NULL,
                LastUnofficialCurrencyCode TEXT NULL,
                IsActive INTEGER NOT NULL DEFAULT 0,
                Status TEXT NULL,
                PfcPrimary TEXT NULL,
                PfcDetailed TEXT NULL,
                PfcConfidenceLevel TEXT NULL
            );
            """);

        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidRecurringSnapshots_UserId ON PlaidRecurringSnapshots(UserId);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidRecurringSnapshots_PlaidItemFk ON PlaidRecurringSnapshots(PlaidItemFk);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidRecurringStreams_SnapshotFk ON PlaidRecurringStreams(SnapshotFk);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_PlaidRecurringStreams_PlaidItemFk_StreamId_Direction ON PlaidRecurringStreams(PlaidItemFk, StreamId, Direction);");
    }
}
