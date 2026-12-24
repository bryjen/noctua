using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.User.Context;
using SmartFinances.Web.Components;
using SmartFinances.Web.Components.ErrorHandling;
using SmartFinances.Web.Components.Sheets;
using SmartFinances.Web.Pages.Finances.Transactions.Components.Filter;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.PageState;

namespace SmartFinances.Web.Pages.Finances.Transactions;

public partial class Index : ComponentBase, IAsyncDisposable
{
    [Inject]
    private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject]
    private PlaidTransactionSyncService PlaidTransactionSyncService { get; set; } = null!;
    [Inject]
    private IUserContext UserContext { get; set; } = null!;
    [Inject]
    private TransactionStateService TransactionState { get; set; } = null!;
    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;
    [Inject]
    private TransactionDataFacade DataFacade { get; set; } = null!;
    [Inject] 
    private NoctuaSonnerService Sonner { get; set; } = null!;
    
    [Inject] 
    private ILoggerFactory LoggerFactory { get; set; } = null!;
    
    private ILogger Logger { get; set; } = null!;

    private string? SelectedAccountId
    {
        get => TransactionState.SelectedAccountId;
        set => TransactionState.SelectedAccountId = value;
    }

    private bool IsPlaidLinked { get; set; }
    private bool IsSyncing { get; set; }
    private List<LinkedAccountView> PlaidAccounts { get; set; } = [];
    private PlaidSyncInfo? LastSyncInfo { get; set; }
    private string? ErrorMessage { get; set; }
    private List<Transaction> AllTransactions { get; set; } = [];
    private List<DailyAggregate> DailyAggregates { get; set; } = [];

    private LinkedAccountView? SelectedAccount =>
        PlaidAccounts.FirstOrDefault(a => a.PlaidAccountId == SelectedAccountId);

    private TransactionInspectorSheet _transactionInspector = null!;
    private AppSourceSheet _appSourceSheet = null!;

    private CancellationTokenSource? _cts;
    private bool _initialLoadStarted;
    private Expression<Func<Transaction, bool>>? _filterExpression;

    private FilterInput? _filterInput = null;

    // Filtering and display state
    private List<Transaction>? _filteredTransactions = null;
    public int TotalCount { get; private set; }
    public int FilteredCount { get; private set; }

    private Dictionary<string, string> AccountLookup =>
        PlaidAccounts.ToDictionary(
            a => a.PlaidAccountId,
            a => a.Mask is not null ? $"{a.Name}_{a.Mask}" : a.Name
        );

    /// <summary>All available column options for the transactions table.</summary>
    protected static readonly ShadcnBlazor.Components.Select.SelectOption<string>[] ColumnOptions =
    [
        new("date", "Date"),
        new("description", "Description"),
        new("account", "Account"),
        new("amount", "Amount"),
        new("merchant", "Merchant"),
        new("category", "Category"),
        new("subcategory", "Subcategory"),
        new("confidence", "Confidence"),
        new("payment_channel", "Payment Channel"),
        new("pending", "Pending"),
    ];

    /// <summary>Visible columns persisted in TransactionState.</summary>
    protected IReadOnlyList<string> VisibleColumns
    {
        get => TransactionState.VisibleColumns;
        set => TransactionState.SetVisibleColumns(value);
    }

    protected override void OnParametersSet()
    {
        Logger = LoggerFactory.CreateLogger("Transactions");
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_initialLoadStarted)
        {
            _initialLoadStarted = true;
            await InitializePageAsync();
        }
    }

    private async Task InitializePageAsync()
    {
        try
        {
            ErrorMessage = null;
            var cts = GetNewCts();
            var userId = await UserContext.GetCurrentUserIdAsync();

            IsPlaidLinked = await PlaidAccountService.IsLinkedAsync(userId, cts.Token);
            if (IsPlaidLinked)
            {
                PlaidAccounts = await PlaidAccountService.GetLinkedAccountsAsync(userId, cts.Token);
                LastSyncInfo = await PlaidTransactionSyncService.GetLastSyncInfoAsync(userId, cts.Token);
            }

            // Restore previous selection or fallback to first account
            var persistedSelection = TransactionState.SelectedAccountId;
            SelectedAccountId = !string.IsNullOrWhiteSpace(persistedSelection)
                ? persistedSelection
                : PlaidAccounts.FirstOrDefault()?.PlaidAccountId;

            await RefreshTransactionsToDisplay(token: cts.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ErrorMessage = "Failed to load account data.";
            Logger.LogError(ex, "Failed to initialize transactions page");
            StateHasChanged();
        }
    }

    private async Task OnAccountSelectedFromSheet(string? accountId)
    {
        SelectedAccountId = accountId;
        var cts = GetNewCts();
        await LoadDailyAggregatesAsync(cts.Token);
        await ApplyFiltersAsync();
        StateHasChanged();
    }

    /// <summary>Applies all filters and updates counts.</summary>
    private Task ApplyFiltersAsync()
    {
        // Get transactions for selected account(s)
        if (SelectedAccountId == "all" || string.IsNullOrWhiteSpace(SelectedAccountId))
        {
            // All Accounts mode - include all transactions
            _filteredTransactions = AllTransactions
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToList();
        }
        else
        {
            // Single account mode
            _filteredTransactions = AllTransactions
                .Where(t => t.PlaidAccountId == SelectedAccountId)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToList();
        }

        // Apply filter expression if present
        if (_filterExpression != null)
        {
            _filteredTransactions = _filteredTransactions
                .AsQueryable()
                .Where(_filterExpression)
                .ToList();
        }

        TotalCount = SelectedAccountId == "all" || string.IsNullOrWhiteSpace(SelectedAccountId)
            ? AllTransactions.Count
            : AllTransactions.Where(t => t.PlaidAccountId == SelectedAccountId).Count();
        FilteredCount = _filteredTransactions.Count;

        return Task.CompletedTask;
    }

    private async Task SyncPlaidTransactionsAsync()
    {
        if (IsSyncing) return;
        IsSyncing = true;
        try
        {
            var cts = GetNewCts();
            var userId = await UserContext.GetCurrentUserIdAsync();
            LastSyncInfo = await PlaidTransactionSyncService.SyncTransactionsAsync( userId, trigger: "Manual", cts.Token);
            PlaidAccounts = await PlaidAccountService.GetLinkedAccountsAsync(userId, cts.Token);

            // Keep selection valid after sync
            if (!string.IsNullOrWhiteSpace(SelectedAccountId)
                && PlaidAccounts.All(a => a.PlaidAccountId != SelectedAccountId))
            {
                SelectedAccountId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
            }

            if (LastSyncInfo is not null && LastSyncInfo.HasChanges)
            {
                await RefreshTransactionsToDisplay(token: cts.Token);
            }
        }
        finally
        {
            IsSyncing = false;
        }
    }

    private async Task RefreshTransactionsToDisplay(CancellationToken token)
    {
        foreach (var account in PlaidAccounts)  // load all transactions for FilterInput
        {
            var tableData = await DataFacade.GetTableDataAsync(account.PlaidAccountId, token);
            AllTransactions.AddRange(tableData.Transactions);
        }

        await LoadDailyAggregatesAsync(token);

        // Apply filters to populate _filteredTransactions
        await ApplyFiltersAsync();
        StateHasChanged();
    }
    

    private Task OpenAppSourceSheetAsync()
    {
        return _appSourceSheet.OpenAsync(PlaidAccounts, SelectedAccountId ?? "");
    }

    private async Task OnFilterChangedAsync(Expression<Func<Transaction, bool>>? expression)
    {
        _filterExpression = expression;
        await ApplyFiltersAsync();
        StateHasChanged();
    }


    private async Task LoadDailyAggregatesAsync(CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(SelectedAccountId) || SelectedAccountId == "all")
        {
            DailyAggregates = [];
            return;
        }

        var tableData = await DataFacade.GetTableDataAsync(SelectedAccountId, ct);
        DailyAggregates = tableData.DailyAggregates;
    }

    private CancellationTokenSource GetNewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        return _cts;
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }

    private async Task ResetFilterInput()
    {
        if (_filterInput is null)
            return;

        await _filterInput.ClearRawText();
        await InvokeAsync(StateHasChanged);
    }

    private Task InspectTransactionAsync(Transaction transaction)
    {
        return _transactionInspector.OpenAsync(transaction);
    }
}
