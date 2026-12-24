using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components;

public partial class TransactionsDataTable : ComponentBase
{
    private DataTable<Transaction>? _tableRef;
    private int _lastTransactionCount = -1;

    [Parameter]
    public List<Transaction>? FilteredTransactions { get; set; }
    [Parameter]
    public IReadOnlyList<string> VisibleColumns { get; set; } = new List<string>();
    [Parameter]
    public Dictionary<string, string> AccountLookup { get; set; } = new();
    [Parameter]
    public EventCallback<Transaction> OnRowClick { get; set; }
    [Parameter]
    public bool IsSyncing { get; set; }

    private bool IsLoading => FilteredTransactions == null;

    protected override async Task OnParametersSetAsync()
    {
        var currentCount = FilteredTransactions?.Count ?? 0;
        if (currentCount != _lastTransactionCount)
        {
            _lastTransactionCount = currentCount;
            if (_tableRef != null)
            {
                await _tableRef.ResetAsync();
            }
        }
    }

    private Task<DataTableResult<Transaction>> FetchTransactionsAsync(DataTableRequest req)
    {
        if (FilteredTransactions == null)
            return Task.FromResult(new DataTableResult<Transaction>([], 0));

        var page = FilteredTransactions.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<Transaction>(page, FilteredTransactions.Count));
    }

    private bool ColVisible(string col) => VisibleColumns.Contains(col);

    private string ResolveAccountName(Transaction t) =>
        AccountLookup.TryGetValue(t.PlaidAccountId, out var name) ? name : "Unknown";

    private string FormatSubcategoryDisplay(Transaction t)
    {
        var subcategory = t.DetailedCategory ?? t.RawDetailedCategory;
        return subcategory ?? "—";
    }
}
