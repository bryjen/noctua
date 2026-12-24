using System.Linq.Expressions;
using SmartFinances.Models.Transactions;
using SmartFinances.Web.Pages.Finances.Transactions.Components.Filter.Models;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components.Filter.Services;

/// Registry entry mapping a filter key to both its display options builder and predicate builder.
public record FilterConfigEntry(
    Func<List<Transaction>, Dictionary<string, string>, List<QueryOption>> BuildOptions,
    Func<string, Expression<Func<Transaction, bool>>> BuildPredicate
);

/// Single source of truth for all filter configurations. Maps filter keys ("account", "confidence", "flow") to their
/// options and predicate builders.
public static class FilterConfig
{
    public static readonly IReadOnlyDictionary<string, FilterConfigEntry> Registry = new Dictionary<string, FilterConfigEntry>
    {
        {
            "account",
            new FilterConfigEntry(
                BuildOptions: (txs, lookup) => OptionsBuilder.BuildAccountOptions(txs, lookup),
                BuildPredicate: FilterBuilder.BuildAccountPredicate
            )
        },
        {
            "confidence",
            new FilterConfigEntry(
                BuildOptions: (txs, _) => OptionsBuilder.BuildConfidenceOptions(txs),
                BuildPredicate: FilterBuilder.BuildConfidencePredicate
            )
        },
        {
            "flow",
            new FilterConfigEntry(
                BuildOptions: (txs, _) => OptionsBuilder.BuildFlowOptions(txs),
                BuildPredicate: FilterBuilder.BuildFlowPredicate
            )
        },
    };
}

/// Builds display options on the filter input dropdown.
static class OptionsBuilder
{
    /// Extracts distinct accounts from transactions and maps to display names.
    /// Display format: account_mask (lowercase), falls back to account ID if not found.
    public static List<QueryOption> BuildAccountOptions(
        List<Transaction> transactions,
        Dictionary<string, string> accountLookup)
    {
        return transactions
            .Select(t => t.PlaidAccountId)
            .Distinct(StringComparer.Ordinal)
            .Select(accId => new QueryOption(
                Text: accountLookup.TryGetValue(accId, out var displayName)
                    ? displayName.Replace(' ', '_').ToLowerInvariant()
                    : accId,
                OptionId: accId
            ))
            .ToList();
    }

    /// Extracts distinct confidence levels (high/low) from transactions.
    public static List<QueryOption> BuildConfidenceOptions(List<Transaction> transactions)
    {
        return transactions
            .Select(t => t.PlaidCategory)
            .Select(cat =>
            {
                var id = cat.Confidence.ToString().ToLower();
                return new QueryOption(Text: id, OptionId: id);
            })
            .Distinct()
            .ToList();
    }

    /// Builds inflow/outflow options based on transaction amounts.
    /// Inflow = negative amount, Outflow = positive amount.
    public static List<QueryOption> BuildFlowOptions(List<Transaction> transactions)
    {
        return transactions
            .GroupBy(t => t.Amount < 0 ? "inflow" : "outflow")
            .Select(g => new QueryOption(Text: g.Key, OptionId: g.Key))
            .ToList();
    }
}

/// Builds LINQ expression predicates for each filter type. Used by FilterConfig registry to create runtime-evaluated filter expressions.
static class FilterBuilder
{
    /// Filters by one or more Plaid account IDs (comma-separated). Example: "acc-123,acc-456"
    public static Expression<Func<Transaction, bool>> BuildAccountPredicate(string rawValue)
    {
        var values = rawValue.Split(',').Select(v => v.Trim()).ToList();
        return t => values.Contains(t.PlaidAccountId);
    }

    /// Filters by confidence level (high/low, case-insensitive). Example: "high,low"
    public static Expression<Func<Transaction, bool>> BuildConfidencePredicate(string rawValue)
    {
        var values = rawValue.Split(',').Select(v => v.Trim().ToLower()).ToList();
        return t => values.Contains(t.PlaidCategory.Confidence.ToString().ToLower());
    }

    /// Filters by transaction direction (inflow/outflow). Inflow = negative amount, Outflow = positive amount. Example: "inflow,outflow"
    public static Expression<Func<Transaction, bool>> BuildFlowPredicate(string rawValue)
    {
        var values = rawValue.Split(',').Select(v => v.Trim().ToLower()).ToList();
        return t => values.Contains(t.Amount < 0 ? "inflow" : "outflow");
    }
}
