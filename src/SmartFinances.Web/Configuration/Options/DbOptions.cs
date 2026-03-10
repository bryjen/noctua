namespace SmartFinances.Web.Configuration.Options;

public enum DatabaseProvider
{
    Sqlite,
    PostgreSQL,
    InMemory
}

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; set; } = DatabaseProvider.Sqlite;

    public string SqliteConnectionString { get; set; } = "Data Source=smartfinances.db";

    public string PostgreSqlConnectionString { get; set; } = string.Empty;

    public string InMemoryDatabaseName { get; set; } = "SmartFinancesDemo";
}
