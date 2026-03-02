using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Core;

public partial class Budget : ComponentBase
{
    // ── Models ───────────────────────────────────────────────────────────────

    public record BudgetCategory(
        string Name,
        string Subtitle,
        string IconName,
        string Color,
        decimal Spent,
        decimal Total);

    public record BudgetTransaction(
        DateTime Date,
        string Merchant,
        string Category,
        decimal Amount);

    // ── Sample data ───────────────────────────────────────────────────────────

    protected List<BudgetCategory> Categories { get; } =
    [
        new("Groceries",      "Essential",        "LuShoppingCart", "#f97316", 350m,  500m),
        new("Dining Out",     "Discretionary",    "LuUtensils",     "#ef4444", 195m,  200m),
        new("Transportation", "Monthly pass",     "LuCar",          "#3b82f6",  85m,  200m),
        new("Utilities",      "Fixed costs",      "LuZap",          "#8b5cf6", 150m,  300m),
        new("Entertainment",  "Fun money",        "LuMonitor",      "#ec4899",  45m,  150m),
        new("Shopping",       "Clothes, gadgets", "LuShoppingBag",  "#f59e0b", 220m,  250m),
        new("Health",         "Gym, pharmacy",    "LuHeart",        "#10b981",  60m,  120m),
    ];

    protected List<BudgetTransaction> RecentTransactions { get; } =
    [
        new(new DateTime(2023, 10, 24), "Whole Foods Market",   "Groceries",     -124.60m),
        new(new DateTime(2023, 10, 23), "Netflix Subscription", "Entertainment",  -15.99m),
        new(new DateTime(2023, 10, 22), "Shell Station",        "Transportation", -48.00m),
        new(new DateTime(2023, 10, 21), "Spotify",              "Entertainment",  -18.99m),
        new(new DateTime(2023, 10, 20), "Target",               "Shopping",       -45.20m),
        new(new DateTime(2023, 10, 19), "AT&T",                 "Utilities",      -89.00m),
        new(new DateTime(2023, 10, 18), "Sushi Zen",            "Dining Out",     -82.30m),
        new(new DateTime(2023, 10, 17), "Trader Joe's",         "Groceries",      -55.30m),
        new(new DateTime(2023, 10, 16), "Uber",                 "Transportation", -14.50m),
        new(new DateTime(2023, 10, 15), "Hulu",                 "Entertainment",  -17.99m),
        new(new DateTime(2023, 10, 14), "Chipotle",             "Dining Out",     -13.45m),
        new(new DateTime(2023, 10, 13), "Planet Fitness",       "Health",         -25.00m),
    ];

    // ── Computed summaries ────────────────────────────────────────────────────

    protected decimal TotalBudget => Categories.Sum(c => c.Total);
    protected decimal TotalSpent  => Categories.Sum(c => c.Spent);
    protected decimal Remaining   => TotalBudget - TotalSpent;
    protected double SpentPercent => TotalBudget == 0 ? 0 : (double)TotalSpent / (double)TotalBudget * 100;

    // ── Helpers ───────────────────────────────────────────────────────────────

    protected static double CategoryPercent(BudgetCategory c) =>
        c.Total == 0 ? 0 : Math.Min(100.0, (double)c.Spent / (double)c.Total * 100.0);

    protected static string ProgressColor(double pct) => pct switch
    {
        > 85 => "#ef4444",
        > 60 => "#f59e0b",
        _    => "#10b981",
    };

    protected static string GetCategoryColor(string name) => name switch
    {
        "Groceries"      => "#f97316",
        "Dining Out"     => "#ef4444",
        "Transportation" => "#3b82f6",
        "Utilities"      => "#8b5cf6",
        "Entertainment"  => "#ec4899",
        "Shopping"       => "#f59e0b",
        "Health"         => "#10b981",
        _                => "#6b7280",
    };

    protected static string GetCategoryBadgeStyle(string name)
    {
        var c = GetCategoryColor(name);
        return $"background-color: {c}22; color: {c}; border-color: {c}44;";
    }
}
