using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Going.Plaid;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.Plaid;
using SmartFinances.Web.Services.Transactions;
using SmartFinances.Web.Services.User;
using SmartFinances.Web.Services.User.Auth;

namespace SmartFinances.Web.Tests.Integration;

/// <summary>
/// Base class for integration tests that provides in-memory database,
/// service provider with DI-registered services, and test lifecycle management.
/// </summary>
public abstract class IntegrationTestBase
{
    protected AppDbContext DbContext { get; private set; } = null!;
    protected IServiceProvider ServiceProvider { get; private set; } = null!;
    private IConfigurationRoot? _configuration;

    [SetUp]
    public virtual void SetUp()
    {
        var configBuilder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddEnvironmentVariables();

        _configuration = configBuilder.Build();

        var services = new ServiceCollection();
        services.AddSingleton(_configuration);

        services.Configure<OAuthSettings>(_configuration.GetSection(OAuthSettings.SectionName));
        services.Configure<AuthModeOptions>(_configuration.GetSection(AuthModeOptions.SectionName));
        services.Configure<DatabaseOptions>(_configuration.GetSection(DatabaseOptions.SectionName));

        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase($"TestDb_{Guid.NewGuid()}")
        );

        services.AddScoped<TransactionService>();
        services.AddScoped<TransactionOrchestrator>();
        services.AddScoped<BudgetService>();

        services.AddScoped<PlaidTransactionMapper>();
        services.AddScoped<PlaidTransactionSyncService>();
        services.AddScoped<PlaidAccountService>();
        services.AddScoped<PlaidDebugFlowService>();

        services.AddScoped<PasswordValidator>();
        services.AddScoped<AuthService>();

        services.AddHttpClient();
        services.AddHttpContextAccessor();

        ServiceProvider = services.BuildServiceProvider();

        DbContext = ServiceProvider.GetRequiredService<AppDbContext>();
        DbContext.Database.EnsureCreated();
    }

    [TearDown]
    public virtual void TearDown()
    {
        DbContext?.Dispose();
        (ServiceProvider as IDisposable)?.Dispose();
    }

    protected T GetService<T>() where T : notnull
    {
        return ServiceProvider.GetRequiredService<T>();
    }

    protected T? GetServiceOrNull<T>() where T : class
    {
        return ServiceProvider.GetService<T>();
    }
}
