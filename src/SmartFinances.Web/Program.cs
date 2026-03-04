using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using SmartFinances.Web;
using SmartFinances.Web.Configuration;
using SmartFinances.Web.Data;
using SmartFinances.Web.Data.Initialization;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.Imports;
using SmartFinances.Web.Services.Plaid;

var englishCulture = CultureInfo.GetCultureInfo("en-US");
CultureInfo.DefaultThreadCurrentCulture = englishCulture;
CultureInfo.DefaultThreadCurrentUICulture = englishCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.ConfigureFrontend();

builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    options.DefaultRequestCulture = new RequestCulture(englishCulture);
    options.SupportedCultures = [englishCulture];
    options.SupportedUICultures = [englishCulture];
});

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.Configure<PlaidOptions>(
    builder.Configuration.GetSection(PlaidOptions.SectionName));
builder.Services.AddHttpClient<IPlaidClient, PlaidClient>();
builder.Services.AddScoped<PlaidDebugFlowService>();
builder.Services.AddScoped<PlaidLinkService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<TransactionImportService>();
builder.Services.AddScoped<ITransactionCsvParser, ScotiabankCsvParser>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    AppDbBootstrapper.EnsureImportSchema(db);
    AppDbBootstrapper.EnsurePlaidSchema(db);
    AppDbBootstrapper.EnsureTransactionSchema(db);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRequestLocalization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
