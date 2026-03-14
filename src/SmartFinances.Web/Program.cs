using System.Globalization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web;
using SmartFinances.Web.Components.Snackbar;
using SmartFinances.Web.Configuration.App;
using SmartFinances.Web.Configuration.Builder;
using SmartFinances.Web.Configuration.Options;
using SmartFinances.Web.Data;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.PageState;
using SmartFinances.Web.Services.Transactions;
using SmartFinances.Web.Services.User;

var englishCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = englishCulture;
CultureInfo.DefaultThreadCurrentUICulture = englishCulture;

var builder = WebApplication.CreateBuilder(args);

_ = builder.ConfigureLogging();
_ = builder.AddPlaid();

// tunnel (ngrok/loophole) stuff
if (builder.Environment.IsDevelopment())
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        // Tunnels often don't provide a "known proxy" IP, so we clear these for dev
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddRazorPages();

builder.Services.ConfigureFrontend();
builder.Services.Configure<AuthModeOptions>(builder.Configuration.GetSection(AuthModeOptions.SectionName));
builder.Services.ConfigureDatabase(builder.Configuration);
builder.Services.ConfigureCookieAuthentication(builder.Configuration, builder.Environment);
builder.Services.ConfigureCoreAiAgents(builder.Configuration);
builder.Services.ConfigureRequestLocalization(englishCulture);

builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<TrackedBudgetService>();
builder.Services.AddScoped<BudgetStateService>();
builder.Services.AddScoped<TransactionStateService>();

builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<TransactionOrchestrator>();
builder.Services.AddScoped<ISnackbar, SnackbarService>();

builder.Services.ConfigureUserAuthServices();
builder.Services.AddScoped<OnboardingService>();
builder.Services.AddSingleton<AppStartupInfo>();

var app = builder.Build();

// tunnel (ngrok/loophole) stuff
if (app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
}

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
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

_ = app.ConfigureAuthEndpoints();
_ = app.ConfigurePlaidEndpoints();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

await app.RunAsync();
