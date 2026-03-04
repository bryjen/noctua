using Microsoft.EntityFrameworkCore;

namespace SmartFinances.Web.Data.Initialization;

public static class AppDbBootstrapper
{
    // Keep EnsureCreated for project workflow, but create feature tables for existing DBs.
    public static void EnsureImportSchema(AppDbContext db)
    {
        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS TransactionImportBatches (
                Id INTEGER NOT NULL CONSTRAINT PK_TransactionImportBatches PRIMARY KEY AUTOINCREMENT,
                FileName TEXT NOT NULL,
                Provider TEXT NOT NULL,
                StartedAtUtc TEXT NOT NULL,
                CompletedAtUtc TEXT NULL,
                Status TEXT NOT NULL,
                TotalRows INTEGER NOT NULL,
                ParsedRows INTEGER NOT NULL,
                InsertedRows INTEGER NOT NULL,
                DuplicateRows INTEGER NOT NULL,
                FailedRows INTEGER NOT NULL,
                WarningRows INTEGER NOT NULL,
                ErrorMessage TEXT NULL
            );
            """);

        db.Database.ExecuteSqlRaw("""
            CREATE TABLE IF NOT EXISTS TransactionImportRows (
                Id INTEGER NOT NULL CONSTRAINT PK_TransactionImportRows PRIMARY KEY AUTOINCREMENT,
                BatchId INTEGER NOT NULL,
                RowNumber INTEGER NOT NULL,
                Outcome TEXT NOT NULL,
                Message TEXT NULL,
                RawDate TEXT NULL,
                RawDescription TEXT NULL,
                RawSubDescription TEXT NULL,
                RawType TEXT NULL,
                RawAmount TEXT NULL,
                RawBalance TEXT NULL,
                InsertedTransactionId INTEGER NULL,
                CONSTRAINT FK_TransactionImportRows_TransactionImportBatches_BatchId FOREIGN KEY (BatchId) REFERENCES TransactionImportBatches (Id) ON DELETE CASCADE,
                CONSTRAINT FK_TransactionImportRows_Transactions_InsertedTransactionId FOREIGN KEY (InsertedTransactionId) REFERENCES Transactions (Id) ON DELETE SET NULL
            );
            """);

        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_TransactionImportBatches_StartedAtUtc ON TransactionImportBatches (StartedAtUtc);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_TransactionImportBatches_Status_StartedAtUtc ON TransactionImportBatches (Status, StartedAtUtc);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_TransactionImportRows_BatchId ON TransactionImportRows (BatchId);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_TransactionImportRows_Outcome ON TransactionImportRows (Outcome);");
        db.Database.ExecuteSqlRaw("CREATE INDEX IF NOT EXISTS IX_TransactionImportRows_InsertedTransactionId ON TransactionImportRows (InsertedTransactionId);");
    }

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
}
