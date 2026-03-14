using System.Text.Json;
using Going.Plaid;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Configuration.Builder;

public static class PlaidConfiguration
{
    public static WebApplicationBuilder AddPlaid(this WebApplicationBuilder builder)
    {
        // configuring options
        var coreKey = $"{FullPlaidOptions.SectionName}:{FullPlaidOptions.PlaidOptionsCoreSectionName}";
        builder.Services.AddPlaid(builder.Configuration.GetSection(coreKey));
        
        var syncKey = $"{FullPlaidOptions.SectionName}:{PlaidSyncOptions.SectionName}";
        builder.Services.Configure<PlaidSyncOptions>(builder.Configuration.GetSection(syncKey));
        
        builder.Services.Configure<FullPlaidOptions>(builder.Configuration.GetSection(FullPlaidOptions.SectionName));
        
        // configuring services
        builder.Services.AddScoped<PlaidDebugFlowService>();
        builder.Services.AddScoped<PlaidTransactionMapper>();
        builder.Services.AddScoped<PlaidAccountService>();
        builder.Services.AddScoped<PlaidTransactionSyncService>();
        builder.Services.AddSingleton<PlaidWebhookTracker>();
        
        return builder;
    }
}