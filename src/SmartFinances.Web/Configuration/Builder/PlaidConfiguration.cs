using System.Text.Json;
using Going.Plaid;
using SmartFinances.Configuration.Options;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Plaid.Webhooks;
using SmartFinances.Services.Plaid.Parsing;
using SmartFinances.Services.Transactions.Enrichment;
using SmartFinances.Services.Transactions;
using Environment = Going.Plaid.Environment;

namespace SmartFinances.Web.Configuration.Builder;

public static class PlaidConfiguration
{
    public static IServiceCollection AddPlaid(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Register Keyed PlaidClients for multi-env support
        services.AddKeyedSingleton<PlaidClient>("sandbox", (sp, key) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<FullPlaidOptions>>().Value;
            var plaidOptions = new PlaidOptions
            {
                Environment = Environment.Sandbox,
                ClientId = options.ClientId,
                Secret = options.Sandbox.Secret,
                ApiVersion = options.ApiVersion
            };
            return new PlaidClient(Microsoft.Extensions.Options.Options.Create(plaidOptions), sp.GetService<System.Net.Http.IHttpClientFactory>());
        });

        services.AddKeyedSingleton<PlaidClient>("production", (sp, key) =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<FullPlaidOptions>>().Value;
            var plaidOptions = new PlaidOptions
            {
                Environment = Environment.Production,
                ClientId = options.ClientId,
                Secret = options.Production.Secret,
                ApiVersion = options.ApiVersion
            };
            return new PlaidClient(Microsoft.Extensions.Options.Options.Create(plaidOptions), sp.GetService<System.Net.Http.IHttpClientFactory>());
        });

        services.AddSingleton<PlaidClientFactory>();

        services.Configure<FullPlaidOptions>(configuration.GetSection(FullPlaidOptions.SectionName));

        // registering sync options separately for easier injection
        services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<FullPlaidOptions>>().Value.Webhook);

        // configuring services
        services.AddScoped<CategoryService>();
        services.AddScoped<PlaidDebugFlowService>();
        services.AddScoped<PlaidEnrichmentService>();
        services.AddScoped<PlaidTransactionMapper>();
        services.AddScoped<PlaidAccountService>();
        services.AddScoped<PlaidTransactionSyncService>();
        services.AddScoped<PlaidWebhookService>();
        services.AddScoped<RecurringTransactionService>();
        services.AddScoped<PlaidRecurringSyncService>();
        services.AddSingleton<PlaidWebhookTracker>();
        services.AddHostedService<PlaidWebhookHealthService>();


        return services;
    }

    public static IServiceCollection AddTransactionEnrichment(
        this IServiceCollection services)
    {
        // enrichment pipeline
        services.AddScoped<EnrichmentCacheService>();
        services.AddScoped<PlaidEnrichmentService>();
        services.AddKeyedScoped<IEnrichmentStage, EnrichmentCacheStage>("cache");
        services.AddKeyedScoped<IEnrichmentStage, PlaidEnrichmentStage>("plaid");
        services.AddScoped<EnrichmentOrchestrator>(sp =>
        {
            List<IEnrichmentStage> enrichers =
            [
                sp.GetRequiredKeyedService<IEnrichmentStage>("cache"),
                sp.GetRequiredKeyedService<IEnrichmentStage>("plaid"),
            ];
            return new EnrichmentOrchestrator(enrichers);
        });

        return services;
    }
}
