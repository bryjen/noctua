using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Core;

public partial class Transactions : ComponentBase
{
    public record TransactionItem(
        DateTime Date,
        string Merchant,
        string Category,
        string Type,
        decimal Amount,
        decimal Balance);

    protected List<TransactionItem> AllTransactions { get; } =
    [
        new(new DateTime(2023, 10, 24), "Starbucks",       "Food & Drink",   "DEBIT",  -5.40m,    4258.00m),
        new(new DateTime(2023, 10, 23), "Spotify",         "Subscriptions",  "DEBIT",  -18.99m,   4252.60m),
        new(new DateTime(2023, 10, 23), "Direct Deposit",  "Income",         "CREDIT", +1200.00m, 4271.59m),
        new(new DateTime(2023, 10, 21), "Uber",            "Transport",      "DEBIT",  -14.50m,   3071.59m),
        new(new DateTime(2023, 10, 20), "Target",          "Shopping",       "DEBIT",  -45.20m,   3086.09m),
        new(new DateTime(2023, 10, 19), "Netflix",         "Subscriptions",  "DEBIT",  -15.49m,   3131.29m),
        new(new DateTime(2023, 10, 18), "Shell Station",   "Transport",      "DEBIT",  -35.00m,   3146.78m),
        new(new DateTime(2023, 10, 15), "Whole Foods",     "Groceries",      "DEBIT",  -124.60m,  3181.78m),
        new(new DateTime(2023, 10, 14), "Amazon",          "Shopping",       "DEBIT",  -67.99m,   3306.38m),
        new(new DateTime(2023, 10, 13), "Chipotle",        "Food & Drink",   "DEBIT",  -13.45m,   3374.37m),
        new(new DateTime(2023, 10, 12), "AT&T",            "Utilities",      "DEBIT",  -89.00m,   3387.82m),
        new(new DateTime(2023, 10, 11), "Lyft",            "Transport",      "DEBIT",  -22.10m,   3476.82m),
        new(new DateTime(2023, 10, 10), "Freelance Work",  "Income",         "CREDIT", +800.00m,  3498.92m),
        new(new DateTime(2023, 10, 9),  "Trader Joe's",    "Groceries",      "DEBIT",  -55.30m,   2698.92m),
        new(new DateTime(2023, 10, 8),  "Hulu",            "Subscriptions",  "DEBIT",  -17.99m,   2754.22m),
        new(new DateTime(2023, 10, 7),  "McDonald's",      "Food & Drink",   "DEBIT",  -9.87m,    2772.21m),
        new(new DateTime(2023, 10, 6),  "Best Buy",        "Shopping",       "DEBIT",  -149.99m,  2782.08m),
        new(new DateTime(2023, 10, 5),  "Exxon",           "Transport",      "DEBIT",  -42.00m,   2932.07m),
        new(new DateTime(2023, 10, 4),  "Planet Fitness",  "Health",         "DEBIT",  -25.00m,   2974.07m),
        new(new DateTime(2023, 10, 3),  "Cheesecake Fctry","Food & Drink",   "DEBIT",  -78.50m,   2999.07m),
        new(new DateTime(2023, 10, 2),  "Salary",          "Income",         "CREDIT", +3200.00m, 3077.57m),
        new(new DateTime(2023, 10, 1),  "Costco",          "Groceries",      "DEBIT",  -212.40m,  -122.43m),
        new(new DateTime(2023, 9, 30),  "Google One",      "Subscriptions",  "DEBIT",  -2.99m,    90.00m),
        new(new DateTime(2023, 9, 29),  "Airbnb",          "Travel",         "DEBIT",  -320.00m,  92.99m),
        new(new DateTime(2023, 9, 28),  "Walgreens",       "Health",         "DEBIT",  -34.20m,   412.99m),
        new(new DateTime(2023, 9, 27),  "Panera Bread",    "Food & Drink",   "DEBIT",  -16.80m,   447.19m),
        new(new DateTime(2023, 9, 26),  "Delta Airlines",  "Travel",         "DEBIT",  -480.00m,  464.00m),
        new(new DateTime(2023, 9, 25),  "Home Depot",      "Shopping",       "DEBIT",  -93.67m,   944.00m),
        new(new DateTime(2023, 9, 24),  "Venmo Transfer",  "Income",         "CREDIT", +150.00m,  1037.67m),
        new(new DateTime(2023, 9, 23),  "Subway",          "Food & Drink",   "DEBIT",  -11.25m,   887.67m),
        new(new DateTime(2023, 9, 22),  "Apple iCloud",    "Subscriptions",  "DEBIT",  -0.99m,    898.92m),
        new(new DateTime(2023, 9, 21),  "Chevron",         "Transport",      "DEBIT",  -38.50m,   899.91m),
        new(new DateTime(2023, 9, 20),  "Kroger",          "Groceries",      "DEBIT",  -88.15m,   938.41m),
        new(new DateTime(2023, 9, 19),  "CVS Pharmacy",    "Health",         "DEBIT",  -27.60m,   1026.56m),
        new(new DateTime(2023, 9, 18),  "Instacart",       "Groceries",      "DEBIT",  -64.90m,   1054.16m),
        new(new DateTime(2023, 9, 17),  "Salary",          "Income",         "CREDIT", +3200.00m, 1119.06m),
        new(new DateTime(2023, 9, 15),  "IKEA",            "Shopping",       "DEBIT",  -215.00m,  -2080.94m),
        new(new DateTime(2023, 9, 14),  "Doordash",        "Food & Drink",   "DEBIT",  -34.99m,   -1865.94m),
        new(new DateTime(2023, 9, 13),  "Disney+",         "Subscriptions",  "DEBIT",  -13.99m,   -1830.95m),
        new(new DateTime(2023, 9, 12),  "Parking Garage",  "Transport",      "DEBIT",  -18.00m,   -1816.96m),
        new(new DateTime(2023, 9, 11),  "Whole Foods",     "Groceries",      "DEBIT",  -97.35m,   -1798.96m),
        new(new DateTime(2023, 9, 10),  "Bonus Payment",   "Income",         "CREDIT", +500.00m,  -1701.61m),
        new(new DateTime(2023, 9, 9),   "REI",             "Shopping",       "DEBIT",  -189.00m,  -2201.61m),
        new(new DateTime(2023, 9, 8),   "Sushi Zen",       "Food & Drink",   "DEBIT",  -82.30m,   -2012.61m),
        new(new DateTime(2023, 9, 7),   "Southwest Air",   "Travel",         "DEBIT",  -224.00m,  -1930.31m),
    ];

    protected string SearchQuery { get; set; } = string.Empty;

    protected IReadOnlyList<TransactionItem> FilteredTransactions =>
        string.IsNullOrWhiteSpace(SearchQuery)
            ? AllTransactions
            : AllTransactions
                .Where(t => t.Merchant.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase)
                         || t.Category.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
                .ToList();

    protected decimal TotalSpending =>
        AllTransactions.Where(t => t.Type == "DEBIT").Sum(t => Math.Abs(t.Amount));

    protected decimal TotalIncome =>
        AllTransactions.Where(t => t.Type == "CREDIT").Sum(t => t.Amount);

    protected decimal NetSavings => TotalIncome - TotalSpending;

    protected static string GetCategoryColor(string category) => category switch
    {
        "Food & Drink"  => "#f97316",
        "Subscriptions" => "#8b5cf6",
        "Income"        => "#10b981",
        "Transport"     => "#3b82f6",
        "Shopping"      => "#ec4899",
        "Groceries"     => "#14b8a6",
        "Utilities"     => "#94a3b8",
        "Health"        => "#f43f5e",
        "Travel"        => "#f59e0b",
        _               => "#6b7280",
    };

    protected static string GetCategoryBadgeStyle(string category)
    {
        var c = GetCategoryColor(category);
        return $"background-color: {c}22; color: {c};";
    }

    protected static string GetAvatarColor(string merchant) =>
        AvatarPalette[Math.Abs(merchant.GetHashCode()) % AvatarPalette.Length];

    private static readonly string[] AvatarPalette =
    [
        "#3b82f6", "#8b5cf6", "#10b981", "#f59e0b",
        "#ec4899", "#ef4444", "#14b8a6", "#f97316",
    ];
}
