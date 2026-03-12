using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.App;

public partial class Dash : ComponentBase
{
    // ── Models ──────────────────────────────────────────────────────────────

    public record StatCard(string Label, string Value, double ChangePercent, string IconName);

    public record DashTransaction(string Name, string Category, decimal Amount, DateTime Date);

    public record SpendingCategory(string Name, decimal Amount, string Color, string TailwindBg);

    public record SavingsGoal(string Name, decimal Current, decimal Target, string Color);

    // ── Sample data ──────────────────────────────────────────────────────────

    protected List<StatCard> Stats { get; } =
    [
        new("Total Balance",      "$12,458.00",  1.0,  "LuWallet"),
        new("Total Income",       "$5,200.00",  10.0,  "LuTrendingUp"),
        new("Remaining Budget",   "$1,559.00",  -5.0,  "LuTarget"),
        new("Net Savings",        "$2,750.00",   3.0,  "LuPiggyBank"),
    ];

    protected List<DashTransaction> Transactions { get; } =
    [
        new("Whole Foods Market",    "Groceries",     -124.58m, new DateTime(2026, 2, 28)),
        new("Netflix Subscription",  "Entertainment",  -23.99m, new DateTime(2026, 2, 27)),
        new("Shell Station",         "Transport",      -48.00m, new DateTime(2026, 2, 26)),
        new("Sushi Zen",             "Dining",         -82.30m, new DateTime(2026, 2, 25)),
        new("Freelance Payment",     "Income",       +1200.00m, new DateTime(2026, 2, 24)),
    ];

    protected List<SpendingCategory> SpendingCategories { get; } =
    [
        new("Housing",   1200m, "#3b82f6", "bg-blue-500"),
        new("Food",       650m, "#10b981", "bg-emerald-500"),
        new("Travel",     350m, "#8b5cf6", "bg-violet-500"),
        new("Transport",  250m, "#f59e0b", "bg-amber-500"),
    ];

    protected List<SavingsGoal> SavingsGoals { get; } =
    [
        new("Emergency Fund",  3500m, 10000m, "#3b82f6"),
        new("New Car",         8500m, 25000m, "#10b981"),
        new("Vacation",        1200m,  3000m, "#8b5cf6"),
    ];

    // ── Donut chart helpers ──────────────────────────────────────────────────

    private const double DonutRadius = 70;
    private const double DonutStroke = 22;
    private double Circumference => 2 * Math.PI * DonutRadius;

    protected string DonutTotalLabel =>
        "$" + SpendingCategories.Sum(c => c.Amount).ToString("N0");

    protected (string Dasharray, string Dashoffset) GetDonutSegment(int index)
    {
        var total    = (double)SpendingCategories.Sum(c => c.Amount);
        var prior    = (double)SpendingCategories.Take(index).Sum(c => c.Amount);
        var current  = (double)SpendingCategories[index].Amount;
        var segLen   = current / total * Circumference;
        var offset   = prior   / total * Circumference;
        return ($"{segLen:F2} {Circumference:F2}", $"{-offset:F2}");
    }

    // ── Formatting helpers ───────────────────────────────────────────────────

    protected static string FormatAmount(decimal amount) =>
        amount >= 0
            ? $"+${amount:N2}"
            : $"-${Math.Abs(amount):N2}";

    protected static string AmountColor(decimal amount) =>
        amount >= 0 ? "text-emerald-400" : "text-red-400";

    protected static string TrendColor(double pct) =>
        pct >= 0 ? "text-emerald-400" : "text-red-400";

    protected static string TrendIcon(double pct) =>
        pct >= 0 ? "LuTrendingUp" : "LuTrendingDown";

    protected static double GoalPercent(SavingsGoal g) =>
        Math.Min(100.0, (double)g.Current / (double)g.Target * 100.0);
}
