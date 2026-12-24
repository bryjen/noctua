using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Transactions;
using SmartFinances.Web.Services.PageState;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components;

public partial class TransactionsBottomPanel : ComponentBase, IAsyncDisposable
{
    [Parameter]
    public List<Transaction> FilteredTransactions { get; set; } = [];
    [Parameter]
    public Dictionary<string, string> AccountLookup { get; set; } = [];
    [Parameter]
    public EventCallback<Transaction> OnTransactionSelected { get; set; }
    [Parameter]
    public bool IsSyncing { get; set; }
    [Parameter]
    public EventCallback OnSyncRequested { get; set; }
    [Parameter]
    public List<DailyAggregate> DailyAggregates { get; set; } = [];

    [Inject]
    private TransactionStateService TransactionState { get; set; } = null!;

    // Persisted state properties
    protected string ActiveTab
    {
        get => TransactionState.ActiveTab;
        set => TransactionState.ActiveTab = value;
    }

    private IReadOnlyList<string> VisibleColumns => TransactionState.VisibleColumns;

    protected bool ColVisible(string key) => VisibleColumns.Contains(key);

    // DataTable providers
    protected Task<DataTableResult<DailyAggregate>> FetchDailyAggregatesAsync(DataTableRequest req)
    {
        var page = DailyAggregates.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<DailyAggregate>(page, DailyAggregates.Count));
    }

    private async Task OnTabChangedAsync(string tabValue)
    {
        ActiveTab = tabValue;
        await InvokeAsync(StateHasChanged);
    }

    public async ValueTask DisposeAsync()
    {
    }
}
