using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;

namespace SmartFinances.Web.Configuration.Builder;

public static class DbConfiguration
{
    public static IServiceCollection ConfigureDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        var options = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>()
                      ?? new DatabaseOptions();

        services.AddDbContextFactory<AppDbContext>(db =>
        {
            switch (options.Provider)
            {
                case DatabaseProvider.Sqlite:
                    if (string.IsNullOrWhiteSpace(options.SqliteConnectionString))
                    {
                        throw new InvalidOperationException("Database:SqliteConnectionString is required for Sqlite provider.");
                    }

                    db.UseSqlite(options.SqliteConnectionString);
                    break;

                case DatabaseProvider.PostgreSQL:
                    if (string.IsNullOrWhiteSpace(options.PostgreSqlConnectionString))
                    {
                        throw new InvalidOperationException("Database:PostgreSqlConnectionString is required for PostgreSQL provider.");
                    }

                    db.UseNpgsql(options.PostgreSqlConnectionString, o =>
                    {
                        o.MigrationsHistoryTable("__EFMigrationsHistory", "noctua");
                    });
                    break;

                case DatabaseProvider.InMemory:
                    if (string.IsNullOrWhiteSpace(options.InMemoryDatabaseName))
                    {
                        throw new InvalidOperationException("Database:InMemoryDatabaseName is required for InMemory provider.");
                    }

                    db.UseInMemoryDatabase(options.InMemoryDatabaseName);
                    break;

                default:
                    throw new InvalidOperationException($"Unsupported database provider: {options.Provider}");
            }
        });

        return services;
    }
}
