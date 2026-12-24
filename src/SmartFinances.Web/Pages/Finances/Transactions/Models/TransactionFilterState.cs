using SmartFinances.Models;

namespace SmartFinances.Web.Pages.Finances.Transactions.Models;

public class TransactionFilterState
{
    public string SearchQuery { get; set; } = "";
    public DateOnly? DateFrom { get; set; }
    public DateOnly? DateTo { get; set; }
    public string? DatePreset { get; set; }
    public List<string> DetailedCategories { get; set; } = [];
    public decimal? AmountMin { get; set; }
    public decimal? AmountMax { get; set; }
    public string? Type { get; set; }
    public bool? Pending { get; set; }
    public List<string> Channels { get; set; } = [];

    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(SearchQuery)
        || DateFrom.HasValue || DateTo.HasValue
        || DetailedCategories.Count > 0
        || AmountMin.HasValue || AmountMax.HasValue
        || Type != null || Pending.HasValue
        || Channels.Count > 0;

    public void Clear(List<CategoryNode>? treeNodes = null)
    {
        SearchQuery = "";
        DateFrom = null; DateTo = null; DatePreset = null;
        DetailedCategories = [];
        AmountMin = null; AmountMax = null;
        Type = null; Pending = null;
        Channels = [];
        if (treeNodes is { Count: > 0 })
            ResetTreeSelection(treeNodes);
    }

    private static void ResetTreeSelection(List<CategoryNode> nodes)
    {
        foreach (var node in nodes)
        {
            node.IsChecked = false;
            if (node.Children.Count > 0)
                ResetTreeSelection(node.Children);
        }
    }
}
