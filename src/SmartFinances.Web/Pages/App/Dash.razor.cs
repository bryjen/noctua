using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;

namespace SmartFinances.Web.Pages.App;

public partial class Dash : ComponentBase
{
    // ── Models ──────────────────────────────────────────────────────────────

    public record StatCard(string Label, string Value, double ChangePercent, string IconName);
    public record Account(string Name, decimal Balance, string Icon);
    public record SpendingCategory(string Name, int Amount, string Color);
    public record DashTransaction(string Name, string Category, decimal Amount, DateTime Date);

    // New Models for Money Movement
    public record MovementSource(string Name, decimal Amount, string IconName, string? BrandColor = null);
    public record MovementSection(decimal Total, List<MovementSource> TopSources, decimal Last3MonthsAvg, double[] ChartData);
    
    // New Model for Detailed Transactions
    public record DetailedTransaction(
        DateTime Date, 
        string Entity, 
        decimal Amount, 
        string Account, 
        string Method, 
        string? Status = null,
        string? AvatarUrl = null,
        string? AvatarInitials = null);

    // ── Sample data ──────────────────────────────────────────────────────────

    protected List<Account> Accounts { get; } =
    [
        new("Credit Card", 12505.87m, "LuCreditCard"),
        new("Treasury", 200000.00m, "LuBox"),
        new("Ops / Payroll", 2023267.12m, "LuBriefcase"),
        new("AP", 226767.82m, "LuArrowDownLeft"),
        new("AR", 0.00m, "LuArrowUpRight")
    ];

    protected List<SpendingCategory> SpendingCategories { get; } =
    [
        new("Groceries", 1250, "hsl(var(--primary))"),
        new("Entertainment", 840, "hsl(var(--secondary))"),
        new("Transport", 620, "#e11d48"),
        new("Dining", 950, "#10b981"),
        new("Rent", 2400, "#f59e0b")
    ];

    protected List<DashTransaction> Transactions { get; } =
    [
        new("Amazon", "Groceries", -84.20m, DateTime.Now.AddDays(-1)),
        new("Netflix", "Entertainment", -15.99m, DateTime.Now.AddDays(-2)),
        new("Uber", "Transport", -24.50m, DateTime.Now.AddDays(-2)),
        new("Starbucks", "Dining", -6.75m, DateTime.Now.AddDays(-3)),
        new("Paycheck", "Income", 4250.00m, DateTime.Now.AddDays(-5)),
        new("Apple Store", "Entertainment", -129.00m, DateTime.Now.AddDays(-6))
    ];

    // Money Movement Mock Data
    protected string SelectedDateRange { get; set; } = "This month";
    protected List<string> DateRangeOptions { get; } = ["Today", "This week", "Past 7 days", "This month", "Past 31 days"];

    protected MovementSection MoneyIn { get; } = new(
        594005.59m,
        [
            new("GenPro", 414983.19m, "LuBriefcase"),
            new("Google", 46814.36m, "LuGlobe"),
            new("Jameson Accounting", 43450.50m, "LuFileText"),
            new("Milgram Brokerage", 34477.09m, "LuTrendingUp")
        ],
        406000m,
        [0.2, 0.4, 0.1, 0.3, 0.8]
    );

    protected MovementSection MoneyOut { get; } = new(
        -319626.63m,
        [
            new("Jordi O'Donnell", -90797.16m, "LuUser"),
            new("Gusto (Payroll)", -90122.53m, "LuDollarSign"),
            new("Google", -44618.44m, "LuGlobe"),
            new("Milgram Brokerage", -36121.89m, "LuTrendingUp")
        ],
        -165000m,
        [0.1, 0.2, 0.15, 0.25, 0.4]
    );

    // Detailed Transactions Mock Data
    protected string ActiveTxTab { get; set; } = "Recent";
    protected List<DetailedTransaction> AllDetailedTransactions { get; } = 
    [
        new(DateTime.Now, "Mercury Working Capital", -2200.00m, "Ops / Payroll", "Working Capital Loan", null, null, "MWC"),
        new(DateTime.Now, "Payment from NASA", 419.00m, "AR", "Request or Invoice Pa...", "Failed", null, "P"),
        new(DateTime.Now, "Payment from Acme Corp", 200.00m, "AR", "Request or Invoice Pa...", null, null, "P"),
        new(DateTime.Now, "To Ops / Payroll", -55810.16m, "AR", "Transfer", null, null, "OP"),
        new(DateTime.Now, "From AR", 55810.16m, "Ops / Payroll", "Transfer", null, null, "AR"),
        new(DateTime.Now, "Lily's Eatery", -0.93m, "Ops / Payroll", "Jane B. ••1234", null, null, "LE"),
        new(DateTime.Now, "Deli 77", -6.91m, "Credit account", "Jane B. ••7742", null, null, "D7"),
        new(DateTime.Now, "Deli 77", -23.28m, "Ops / Payroll", "Landon S. ••4929", null, null, "D7"),
        new(DateTime.Now, "Office Stop Co.", -287.89m, "Ops / Payroll", "Jessica A. ••9914", null, null, "OS"),
        new(DateTime.Now, "Trader John's", -53.49m, "Credit account", "Landon S. ••0331", null, null, "TJ")
    ];

    // ── Donut chart helpers ──────────────────────────────────────────────────

    protected const int DonutRadius = 70;
    protected const int DonutStroke = 12;

    protected string DonutTotalLabel =>
        SpendingCategories.Sum(c => c.Amount).ToString("C0");

    protected (string DashArray, string DashOffset) GetDonutSegment(int index)
    {
        var total = SpendingCategories.Sum(c => c.Amount);
        var circumference = 2 * Math.PI * DonutRadius;
        var slice = (double)SpendingCategories[index].Amount / total * circumference;
        var offset = (double)SpendingCategories.Take(index).Sum(x => x.Amount) / total * circumference;
        return ($"{slice:F2} {(circumference - slice):F2}", $"-{offset:F2}");
    }

    protected static string GetTransactionIcon(string category) => category switch
    {
        "Groceries"     => "LuShoppingCart",
        "Entertainment" => "LuMonitor",
        "Transport"     => "LuCar",
        "Dining"        => "LuUtensils",
        "Income"        => "LuDollarSign",
        _               => "LuCircle",
    };

    // ── DataTable Data Provider ──────────────────────────────────────────────

    protected Task<DataTableResult<DetailedTransaction>> FetchDetailedTransactionsAsync(DataTableRequest request)
    {
        // Simple mock implementation of sorting/paging
        var data = AllDetailedTransactions.AsQueryable();
        
        // Sorting would go here but for mock let's just use the list
        var results = AllDetailedTransactions
            .Skip(request.Page * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return Task.FromResult(new DataTableResult<DetailedTransaction>(results, AllDetailedTransactions.Count));
    }
}
