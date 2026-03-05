using Microsoft.EntityFrameworkCore;

namespace SmartFinances.Web.Data.Initialization;

public static class AppDbBootstrapper
{
    public static void EnsureTransactionSchema(AppDbContext db)
    {
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Merchant TEXT NULL;"); } catch { /* already exists */ }
        try { db.Database.ExecuteSqlRaw("ALTER TABLE Transactions ADD COLUMN Category TEXT NULL;"); } catch { /* already exists */ }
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
        try { db.Database.ExecuteSqlRaw("ALTER TABLE PlaidSyncRecords ADD COLUMN PagesFetched INTEGER NOT NULL DEFAULT 0;"); } catch { /* already exists */ }
    }
}
