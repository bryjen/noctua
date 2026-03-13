using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Sheet.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.User.Context;
using SmartFinances.Web.Services.Plaid;
using SmartFinances.Web.Services.Transactions;
using SmartFinances.Web.Services;
using SmartFinances.Web.Components.Charts.DoughnutChart;
using SmartFinances.Web.Components.Charts.LineChart;
using SmartFinances.Web.Components.Charts.CreditDebitChart;

namespace SmartFinances.Web.Pages.App;

public partial class Dash : ComponentBase
{
    [Inject] private IUserContext UserContext { get; set; } = default!;
    [Inject] private PlaidAccountService AccountService { get; set; } = default!;
    [Inject] private TransactionService TransactionService { get; set; } = default!;
    [Inject] private BudgetService BudgetService { get; set; } = default!;
    [Inject] private TrackedBudgetService TrackedBudgetService { get; set; } = default!;
    [Inject] private ShadcnBlazor.Components.Sheet.Services.ISheetService SheetService { get; set; } = default!;

    private Guid userId;
    private DataTable<SmartFinances.Web.Models.Transaction>? _tableRef;
    private List<SmartFinances.Web.Models.Transaction> _currentTableTransactions = [];
    private List<TrackedBudgetService.TrackedBudgetViewModel> _trackedBudgets = [];
    protected DoughnutChartSelection? SelectedCategorySelection { get; set; }

    protected TrackedBudgetService.TrackedBudgetViewModel? SelectedTrackedBudget =>
        SelectedCategorySelection != null
            ? _trackedBudgets.FirstOrDefault(b => string.Equals(b.Budget.Category, SelectedCategorySelection.Name, StringComparison.OrdinalIgnoreCase))
            : null;

    // ── Models ──────────────────────────────────────────────────────────────

    public record StatCard(string Label, string Value, double ChangePercent, string IconName);
    public record Account(string Id, string Name, decimal Balance, string Icon);
    public record SpendingCategory(string Name, int Amount, string Color);
    public record DashTransaction(string Name, string Category, decimal Amount, DateTime Date);
    public record ChartPoint(string Date, decimal Balance);

    public record MovementSource(string Name, decimal Amount, string IconName, string? BrandColor = null);
    public record MovementSection(decimal Total, List<MovementSource> TopSources, decimal Last3MonthsAvg, double[] ChartData);
    
    public record DetailedTransaction(
        DateTime Date, 
        string Entity, 
        decimal Amount, 
        string Account, 
        string Method, 
        string? Status = null,
        string? AvatarUrl = null,
        string? AvatarInitials = null);

    // ── State ───────────────────────────────────────────────────────────────

    protected decimal TotalBalance { get; set; }
    protected decimal CreditBalance { get; set; }
    protected decimal AvailableCredit { get; set; }
    protected decimal CreditLimit { get; set; }
    protected List<Account> Accounts { get; set; } = [];
    protected List<SpendingCategory> SpendingCategories { get; set; } = [];
    protected List<DashTransaction> Transactions { get; set; } = [];
    protected List<ChartPoint> BalanceHistory { get; set; } = [];
    protected MovementSection MoneyIn { get; set; } = new(0, [], 0, []);
    protected MovementSection MoneyOut { get; set; } = new(0, [], 0, []);

    protected string SelectedDateRange { get; set; } = "This month";
    protected List<string> DateRangeOptions { get; } = ["Today", "This week", "Past 7 days", "This month", "Past 31 days"];
    protected string ActiveTxTab { get; set; } = "Recent";

    // ── Lifecycle ───────────────────────────────────────────────────────────

    protected override async Task OnInitializedAsync()
    {
        userId = await UserContext.GetCurrentUserIdAsync();
        await LoadDashboardDataAsync();
    }

    private async Task LoadDashboardDataAsync()
    {
        var linkedAccounts = await AccountService.GetLinkedAccountsAsync(userId);
        
        // Populate Accounts Side Panel
        Accounts = linkedAccounts.Select(a => new Account(
            a.PlaidAccountId,
            a.Name ?? a.OfficialName ?? "Unknown Account",
            a.CurrentBalance ?? 0,
            GetIconForAccount(a.AccountType)
        )).ToList();

        // Calculate Total Portfolio Balance
        TotalBalance = linkedAccounts.Sum(a => a.CurrentBalance ?? 0);

        // Populate Credit Card Section
        var creditCards = linkedAccounts.Where(a => a.AccountType == AccountType.Credit).ToList();
        CreditBalance = creditCards.Sum(a => a.CurrentBalance ?? 0);
        AvailableCredit = creditCards.Sum(a => a.AvailableBalance ?? 0);
        CreditLimit = CreditBalance + AvailableCredit;

        // Fetch Transactions for Cash Flow and Trends
        await LoadCashFlowMetricsAsync();

        // Populate the small "Recent Transactions" card list (Top 6)
        var allTx = await TransactionService.GetPageAsync(userId, 0, 6);
        Transactions = allTx.Select(t => new DashTransaction(
            t.Merchant ?? t.Description,
            t.Category ?? "Other",
            t.Amount,
            t.Date
        )).ToList();
        
        StateHasChanged();
    }

    private async Task LoadCashFlowMetricsAsync()
    {
        var (start, end) = GetDateRange(SelectedDateRange);
        var transactions = await TransactionService.GetForDateRangeAsync(userId, start, end);

        var txByDate = transactions.GroupBy(t => t.Date.Date)
            .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));

        var balancePoints = new List<ChartPoint>();
        var dateCursor = end;
        var runningBal = TotalBalance;

        while (dateCursor >= start)
        {
            balancePoints.Insert(0, new ChartPoint(dateCursor.ToString("MMM d"), runningBal));
            
            var dt = dateCursor.ToDateTime(TimeOnly.MinValue);
            if (txByDate.TryGetValue(dt, out var netChange))
            {
                runningBal += netChange;
            }
            dateCursor = dateCursor.AddDays(-1);
        }
        BalanceHistory = balancePoints;

        var incomeTx = transactions.Where(t => t.Amount < 0).ToList();
        var spendingTx = transactions.Where(t => t.Amount > 0).ToList();

        MoneyIn = new MovementSection(
            incomeTx.Sum(t => -t.Amount),
            incomeTx.GroupBy(t => t.Merchant ?? t.Description)
                    .Select(g => new MovementSource(g.Key, -g.Sum(t => t.Amount), "LuArrowDownLeft"))
                    .OrderByDescending(s => s.Amount)
                    .Take(4).ToList(),
            0,
            new[] { 0.4, 0.6, 0.8, 0.5, 0.9 } // Simulated sparkline
        );

        MoneyOut = new MovementSection(
            spendingTx.Sum(t => t.Amount),
            spendingTx.GroupBy(t => t.Merchant ?? t.Description)
                    .Select(g => new MovementSource(g.Key, g.Sum(t => t.Amount), "LuShoppingCart"))
                    .OrderByDescending(s => s.Amount)
                    .Take(4).ToList(),
            0,
            new[] { 0.2, 0.3, 0.5, 0.4, 0.6 } // Simulated sparkline
        );

        var categoryColors = new[] { "#6366f1", "#10b981", "#f59e0b", "#e11d48", "#8b5cf6", "#06b6d4", "#ec4899" };
        SpendingCategories = spendingTx.GroupBy(t => t.Category ?? "Other")
            .Select((g, i) => new SpendingCategory(g.Key, (int)g.Sum(t => t.Amount), categoryColors[i % categoryColors.Length]))
            .OrderByDescending(c => c.Amount)
            .ToList();

        // Load tracked budgets for the current month to show budget cards on selection
        var now = DateTime.UtcNow;
        var categorySpend = spendingTx.GroupBy(t => t.Category ?? "Other")
            .Select(g => new BudgetService.CategorySpend(g.Key, g.Sum(t => t.Amount), g.Count()))
            .ToList();
        
        _trackedBudgets = await TrackedBudgetService.GetViewModelsAsync(userId, now.Month, now.Year, categorySpend);
    }

    // ── Interaction ──────────────────────────────────────────────────────────

    protected async Task OnDateRangeSelectedAsync(string range)
    {
        SelectedDateRange = range;
        SelectedCategorySelection = null; // Reset selection on date change
        await LoadCashFlowMetricsAsync();
        if (_tableRef is not null)
        {
            await _tableRef.ResetAsync();
        }
        StateHasChanged();
    }

    protected Task OnCategorySliceSelected(DoughnutChartSelection? selection)
    {
        SelectedCategorySelection = selection;
        StateHasChanged();
        return Task.CompletedTask;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private string GetIconForAccount(AccountType type) => type switch
    {
        AccountType.Depository => "LuBox",
        AccountType.Credit     => "LuCreditCard",
        AccountType.Investment => "LuTrendingUp",
        AccountType.Loan       => "LuDollarSign",
        _                      => "LuBox"
    };

    private string GetAccountName(string accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId)) return string.Empty;
        var account = Accounts.FirstOrDefault(a => a.Id == accountId);
        return account?.Name ?? accountId;
    }

    private (DateOnly Start, DateOnly End) GetDateRange(string range)
    {
        var now = DateTime.UtcNow;
        var end = DateOnly.FromDateTime(now);
        var start = range switch
        {
            "Today"        => end,
            "This week"    => DateOnly.FromDateTime(now.AddDays(-(int)now.DayOfWeek)),
            "Past 7 days"  => end.AddDays(-7),
            "This month"   => new DateOnly(end.Year, end.Month, 1),
            "Past 31 days" => end.AddDays(-31),
            _              => new DateOnly(end.Year, end.Month, 1)
        };
        return (start, end);
    }

    protected const int DonutRadius = 70;
    protected const int DonutStroke = 12;

    protected string DonutTotalLabel =>
        SpendingCategories.Any() ? SpendingCategories.Sum(c => c.Amount).ToString("C0") : "$0";

    protected (string DashArray, string DashOffset) GetDonutSegment(int index)
    {
        if (!SpendingCategories.Any()) return ("0 1", "0");
        var total = SpendingCategories.Sum(c => c.Amount);
        if (total == 0) return ("0 1", "0");
        var circumference = 2 * Math.PI * DonutRadius;
        var slice = (double)SpendingCategories[index].Amount / total * circumference;
        var offset = (double)SpendingCategories.Take(index).Sum(x => x.Amount) / total * circumference;
        return ($"{slice:F2} {(circumference - slice):F2}", $"-{offset:F2}");
    }

    protected static string GetTransactionIcon(string? category) => category?.ToLower() switch
    {
        "groceries"     => "LuShoppingCart",
        "entertainment" => "LuMonitor",
        "transport"     => "LuCar",
        "dining"        => "LuUtensils",
        "income"        => "LuDollarSign",
        _               => "LuCircle",
    };

    private string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return "??";
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 2) return (parts[0][0].ToString() + parts[1][0].ToString()).ToUpper();
        return name[..Math.Min(2, name.Length)].ToUpper();
    }

    protected static string GetCategoryCode(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return "N/A";

        var letters = new string(category.Where(char.IsLetterOrDigit).ToArray());
        if (letters.Length == 0)
            return "N/A";

        return letters.Length <= 3
            ? letters.ToUpperInvariant()
            : letters[..3].ToUpperInvariant();
    }

    // ── Data Providers ───────────────────────────────────────────────────────

    protected async Task<DataTableResult<SmartFinances.Web.Models.Transaction>> FetchDetailedTransactionsAsync(DataTableRequest request)
    {
        var (start, end) = GetDateRange(SelectedDateRange);
        
        var txResult = await TransactionService.GetPageAsync(
            userId,
            request.Page * request.PageSize,
            request.PageSize,
            from: start,
            to: end);

        _currentTableTransactions = txResult.ToList();
        var totalCount = await TransactionService.GetCountAsync(userId, from: start, to: end);

        return new DataTableResult<SmartFinances.Web.Models.Transaction>(txResult, totalCount);
    }

    protected string GenerateHighlightedRowsCss()
    {
        if (SelectedCategorySelection == null || _currentTableTransactions.Count == 0)
            return string.Empty;

        var matchingIndices = _currentTableTransactions
            .Select((t, idx) => string.Equals(t.Category, SelectedCategorySelection.Name, StringComparison.OrdinalIgnoreCase) ? idx + 1 : -1)
            .Where(idx => idx > 0)
            .ToList();

        if (matchingIndices.Count == 0)
            return string.Empty;

        var selectors = string.Join(",\n", matchingIndices.Select(idx => $"tbody tr:nth-child({idx})"));
        return $@"{selectors} {{
                    background: oklch(from var(--primary) l c h / 0.1);
                    border-left: 2px solid var(--primary);
                }}";
    }

    protected Task InspectTransactionAsync(SmartFinances.Web.Models.Transaction transaction)
    {
        var options = new SheetOptions
        {
            Side = SheetSide.Left,
            Size = "35vw"
        };
        var parameters = new SheetParameters
        {
            { "Transaction", transaction },
            { "SheetOptions", options }
        };

        SheetService.Show<Components.TransactionInspectorDialog>(parameters);
        return Task.CompletedTask;
    }
}
