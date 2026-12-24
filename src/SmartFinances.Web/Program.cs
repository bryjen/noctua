using System.Globalization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web;
using SmartFinances.Configuration.App;
using SmartFinances.Web.Configuration.Builder;
using SmartFinances.Web.Configuration.Builder.Logging;
using SmartFinances.Configuration.Options;
using SmartFinances.Data;
using SmartFinances.Services;
using SmartFinances.Services.Correlation;
using SmartFinances.Web.Services.PageState;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.User;

var englishCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = englishCulture;
CultureInfo.DefaultThreadCurrentUICulture = englishCulture;

var builder = WebApplication.CreateBuilder(args);

_ = builder.ConfigureLogging();

builder.Services.AddPlaid(builder.Configuration);
builder.Services.AddTransactionEnrichment();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // Tunnels (like ngrok/loophole/cloudflare) often don't provide a "known proxy" IP, so we clear these
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRazorPages();

builder.Services.AddControllers();

// Correlation context services (for circuit + operation tracking)
builder.Services.AddScoped<IOperationContext, OperationContext>();
builder.Services.AddScoped<CorrelationCircuitHandler>();
builder.Services.AddScoped<CorrelationDelegatingHandler>();

builder.Services.ConfigureFrontend();
builder.Services.Configure<AuthModeOptions>(builder.Configuration.GetSection(AuthModeOptions.SectionName));
builder.Services.Configure<JinaOptions>(builder.Configuration.GetSection(JinaOptions.SectionName));
builder.Services.ConfigureDatabase(builder.Configuration);
builder.Services.ConfigureCookieAuthentication(builder.Configuration, builder.Environment);
builder.Services.ConfigureLLMs(builder, builder.Configuration);
builder.Services.ConfigureRequestLocalization(englishCulture);

builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<TrackedBudgetService>();
builder.Services.AddScoped<BudgetStateService>();

builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<TransactionOrchestrator>();
builder.Services.AddScoped<SmartFinances.Web.Services.TransactionDataFacade>();


builder.Services.ConfigureUserAuthServices(builder.Configuration);
builder.Services.AddScoped<OnboardingService>();
builder.Services.AddSingleton<AppStartupInfo>();

var app = builder.Build();

app.UseForwardedHeaders();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (db.Database.IsNpgsql())
    {
        // fuck ai agents bro wtf is this shit
        // db.Database.Migrate();
    }
    else
    {
        db.Database.EnsureCreated();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapControllers();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// forces loading of assemblies before program runs, ensures no lazy loading
// (which can cause a noticeable stutter when first loading a page, ex. the chats page)
_ = typeof(SmartFinances.Ui.Ai._Imports);

await app.RunAsync();
