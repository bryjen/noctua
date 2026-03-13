using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Dialog.Services;
using ShadcnBlazor.Components.Select;
using ShadcnBlazor.Components.Sheet.Models;
using ShadcnBlazor.Components.Sheet.Services;
using SmartFinances.Web.Components;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.User.Context;
using SmartFinances.Web.Services.PageState;
using SmartFinances.Web.Services.Plaid;
using SmartFinances.Web.Services.Transactions;

namespace SmartFinances.Web.Pages.App.Transactions;

// ── Filter state ──────────────────────────────────────────────────────
// All filter state is held in these fields. Changes trigger ReapplyFilter().

public partial class Transactions : ComponentBase, IAsyncDisposable
{
    [Inject] 
    private TransactionService TransactionService { get; set; } = null!;
    [Inject] 
    private TransactionOrchestrator TransactionOrchestrator { get; set; } = null!;
    [Inject] 
    private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] 
    private PlaidAccountService PlaidAccountService { get; set; } = null!;
    [Inject] 
    private PlaidTransactionSyncService PlaidTransactionSyncService { get; set; } = null!;
    [Inject]
    private IUserContext UserContext { get; set; } = null!;
    [Inject]
    private IDialogService DialogService { get; set; } = null!;
    [Inject]
    private ISheetService SheetService { get; set; } = null!;
    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;
    [Inject]
    private TransactionStateService TransactionState { get; set; } = null!;

    protected const string InputClass =
        "h-9 w-full rounded-md border border-border bg-background px-3 text-sm text-foreground " +
        "placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring";

    protected const string LabelClass = "block text-sm font-medium text-foreground mb-1.5";

    private const string AllAccountsKey = "all";
    private const string AllOutflowKey = "all-outflow";
    private const string AllInflowKey = "all-inflow";
    private const string LegacyAllOutflowKey = "all-debit";
    private const string LegacyAllInflowKey = "all-credit";

    private enum AccountScopeKind
    {
        Account,
        All,
        AllOutflow,
        AllInflow
    }

    private sealed record AccountScope(AccountScopeKind Kind, string? AccountId = null);

    private AccountScope _scope = new(AccountScopeKind.All);


    // DataTable ref — used to reset to page 1 after search/sync/add
    private DataTable<Transaction> _tableRef = null!;
    private DataTable<DailyAggregate> _dailyTableRef = null!;

    private DateOnly _rangeStart = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    private DateOnly _rangeEnd   = DateOnly.FromDateTime(DateTime.Today);

    protected string? ActivePreset { get; private set; } = "1M";

    protected DateOnly? RangeStart
    {
        get => _rangeStart;
        set { _rangeStart = value ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1)); ActivePreset = null; _ = RefreshRangeTotalsAsync(CancellationToken); }
    }

    protected DateOnly? RangeEnd
    {
        get => _rangeEnd;
        set { _rangeEnd = value ?? DateOnly.FromDateTime(DateTime.Today); ActivePreset = null; _ = RefreshRangeTotalsAsync(CancellationToken); }
    }

    protected void ApplyPreset(string preset)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _rangeStart = preset switch
        {
            "1W"  => today.AddDays(-7),
            "1M"  => today.AddMonths(-1),
            "3M"  => today.AddMonths(-3),
            "6M"  => today.AddMonths(-6),
            "YTD" => new DateOnly(today.Year, 1, 1),
            _     => today.AddMonths(-1),
        };
        _rangeEnd = today;
        ActivePreset = preset;
        _ = RefreshRangeTotalsAsync(CancellationToken);
    }

    private List<DebitCreditDailyPoint> _debitCreditSeries = [];

    protected IReadOnlyList<string> ChartLabels { get; private set; } = [];
    protected IReadOnlyList<double> ChartDebit  { get; private set; } = [];
    protected IReadOnlyList<double> ChartCredit { get; private set; } = [];

    private void RebuildChartSeries()
    {
        var filtered = _debitCreditSeries
            .Where(p => p.Date >= _rangeStart && p.Date <= _rangeEnd)
            .ToList();

        ChartLabels = filtered.Select(p => p.Label).ToList();

        var cumulDebit  = new List<double>(filtered.Count);
        var cumulCredit = new List<double>(filtered.Count);
        double runDebit = 0, runCredit = 0;
        foreach (var p in filtered)
        {
            runDebit  += p.Inflow;
            runCredit += p.Outflow;
            cumulDebit.Add(runDebit);
            cumulCredit.Add(runCredit);
        }
        ChartDebit  = cumulDebit;
        ChartCredit = cumulCredit;
    }

    protected List<DailyAggregate> DailyAggregates { get; set; } = [];

    protected decimal TotalSpending { get; set; }
    protected decimal TotalIncome { get; set; }
    protected decimal NetSavings => TotalIncome - TotalSpending;

    protected string NetSavingsInteger => (NetSavings < 0 ? "-" : "") + "$" + Math.Floor(Math.Abs(NetSavings)).ToString("N0");
    protected string NetSavingsCents => "." + ((int)(Math.Abs(NetSavings) * 100) % 100).ToString("D2");
    protected string PeriodLabel => $"Net change — {DateTime.Today:MMMM}";
    protected string LastSyncText => LastSyncInfo?.LastSyncedAt is { } syncedAt 
        ? $"Last synced: {syncedAt.ToLocalTime():MMM d, yyyy 'at' h:mm tt}"
        : "Never synced";
    
    private CancellationTokenSource GetNewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        return _cts;
    }

    protected LinkedAccountView? SelectedAccount =>
        PlaidAccounts.FirstOrDefault(a => a.PlaidAccountId == _selectedAccountId);

    protected bool IsPlaidLinked { get; set; }
    protected bool IsSyncing { get; set; }
    protected List<LinkedAccountView> PlaidAccounts { get; set; } = [];
    protected PlaidSyncInfo? LastSyncInfo { get; set; }

    // Account ID → display name lookup, built from PlaidAccounts
    private Dictionary<string, string> _accountById = [];

    private string? _selectedAccountId;
    protected string? SelectedAccountId
    {
        get => _selectedAccountId;
        set
        {
            if (_selectedAccountId == value) return;
            _selectedAccountId = value;

            if (!string.IsNullOrWhiteSpace(value))
            {
                _scope = new AccountScope(AccountScopeKind.Account, value);
                TransactionState.SelectedAccountId = ScopeSelectionKey;
            }

            _ = OnAccountSelected(value);
        }
    }


    protected string ActiveTab
    {
        get => TransactionState.ActiveTab;
        set => TransactionState.ActiveTab = value;
    }
    
    // ── Bottom Panel Tab ──────────────────────────────────────────────────────

    // ── Column visibility ─────────────────────────────────────────────────────
    protected IReadOnlyList<string> VisibleColumns
    {
        get => TransactionState.VisibleColumns;
        set => TransactionState.SetVisibleColumns(value);
    }

    protected bool ColVisible(string key) => VisibleColumns.Contains(key);

    protected static readonly SelectOption<string>[] ColumnOptions =
    [
        new("date",            "Date"),
        new("description",     "Description"),
        new("account",         "Account"),
        new("type",            "Type"),
        new("amount",          "Amount"),
        new("balance",         "Balance"),
        new("merchant",        "Merchant"),
        new("category",        "Category"),
        new("subcategory",     "Subcategory"),
        new("confidence",      "Confidence"),
        new("payment_channel", "Payment Channel"),
        new("pending",         "Pending"),
    ];

    private CancellationTokenSource? _cts;
    private CancellationToken CancellationToken => _cts?.Token ?? default;

    private bool IsInitialLoading { get; set; } = true;
    private bool _initialLoadStarted;
    private bool _searchPanelPinInitialized;
    private IJSObjectReference? _pinModule;
    private const string SearchPanelPinKey = "transactions-overview-search-controls";

    // ── Filter state ──────────────────────────────────────────────────────
    private List<Transaction> _allTransactions = [];
    private List<Transaction> _filteredTransactions = [];

    private string _searchQuery = "";
    private DateOnly? _filterDateFromValue;
    private DateOnly? _filterDateToValue;
    private string? _filterDatePreset;
    private List<string> _filterDetailedCategories = [];  // Subcategory (leaf) keys from tree
    private List<CategoryNode> _categoryTreeNodes = [];    // Hierarchical category tree
    private decimal? _filterAmountMin;
    private decimal? _filterAmountMax;
    private string? _filterType;       // null = all, "Outflow", "Inflow"
    private bool? _filterPending;
    private List<string> _filterChannels = [];

    protected DateOnly? FilterDateFrom
    {
        get => _filterDateFromValue;
        set { _filterDateFromValue = value; OnDateRangeChanged(); }
    }

    protected DateOnly? FilterDateTo
    {
        get => _filterDateToValue;
        set { _filterDateToValue = value; OnDateRangeChanged(); }
    }

    private bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(_searchQuery)
        || _filterDateFromValue.HasValue || _filterDateToValue.HasValue
        || _filterDetailedCategories.Count > 0
        || _filterAmountMin.HasValue || _filterAmountMax.HasValue
        || _filterType != null
        || _filterPending.HasValue
        || _filterChannels.Count > 0;

    private static AccountScope ParseScope(string? selectionKey)
    {
        if (string.IsNullOrWhiteSpace(selectionKey) || selectionKey == AllAccountsKey)
            return new AccountScope(AccountScopeKind.All);
        if (selectionKey == AllOutflowKey || selectionKey == LegacyAllOutflowKey)
            return new AccountScope(AccountScopeKind.AllOutflow);
        if (selectionKey == AllInflowKey || selectionKey == LegacyAllInflowKey)
            return new AccountScope(AccountScopeKind.AllInflow);
        return new AccountScope(AccountScopeKind.Account, selectionKey);
    }


    private static string ToSelectionKey(AccountScope scope)
        => scope.Kind switch
        {
            AccountScopeKind.Account => scope.AccountId ?? AllAccountsKey,
            AccountScopeKind.AllOutflow => AllOutflowKey,
            AccountScopeKind.AllInflow => AllInflowKey,
            _ => AllAccountsKey
        };

    private string ScopeSelectionKey => ToSelectionKey(_scope);

    private string? ScopedAccountId => _scope.Kind == AccountScopeKind.Account ? _scope.AccountId : null;

    private string? ScopedTypeFilter => _scope.Kind switch
    {
        AccountScopeKind.AllOutflow => "Outflow",
        AccountScopeKind.AllInflow => "Inflow",
        _ => null
    };

    private static bool IsInflow(Transaction transaction)
        => transaction.Amount < 0;

    private static bool IsOutflow(Transaction transaction)
        => transaction.Amount > 0;

    private IEnumerable<Transaction> ApplyScopeTypeFilter(IEnumerable<Transaction> transactions)
    {
        var typeFilter = ScopedTypeFilter;
        if (typeFilter is null)
            return transactions;

        return typeFilter == "Inflow"
            ? transactions.Where(IsInflow)
            : transactions.Where(IsOutflow);
    }

    private static List<DebitCreditDailyPoint> BuildDebitCreditSeries(IEnumerable<Transaction> transactions)
    {
        return transactions
            .GroupBy(t => t.Date.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var outflow = (double)g.Where(IsOutflow).Sum(t => t.Amount);
                var inflow = (double)g.Where(IsInflow).Sum(t => -t.Amount);
                return new DebitCreditDailyPoint(
                    DateOnly.FromDateTime(g.Key),
                    g.Key.ToString("MMM d"),
                    outflow,
                    inflow);
            })
            .ToList();
    }

    private static List<DailyAggregate> BuildDailyAggregates(IEnumerable<Transaction> transactions)
    {
        return transactions
            .GroupBy(t => t.Date.Date)
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var inflows = g.Where(IsInflow).Sum(t => -t.Amount);
                var outflows = g.Where(IsOutflow).Sum(t => t.Amount);
                var net     = inflows - outflows;
                return new DailyAggregate(g.Key, net, g.Last().Balance, g.Count());
            })
            .ToList();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_initialLoadStarted)
        {
            _initialLoadStarted = true;
            await InitializePageAsync();
        }

        if (!_searchPanelPinInitialized)
        {
            await EnsureSearchPanelPinAsync();
        }
    }

    private async Task InitializePageAsync()
    {
        var cts = GetNewCts();
        var ct = cts.Token;

        _searchQuery = TransactionState.SearchQuery;

        var userId = await UserContext.GetCurrentUserIdAsync();
        IsPlaidLinked = await PlaidAccountService.IsLinkedAsync(userId, ct);
        if (IsPlaidLinked)
        {
            await RefreshPlaidAccountsAsync(userId, ct);
            LastSyncInfo = await PlaidTransactionSyncService.GetLastSyncInfoAsync(userId, ct);
        }

        // Restore previous selection when possible; fallback to first account.
        var persistedSelection = TransactionState.SelectedAccountId;
        _scope = ParseScope(persistedSelection);

        if (string.IsNullOrWhiteSpace(persistedSelection))
        {
            var fallbackId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
            if (fallbackId is not null)
                _scope = new AccountScope(AccountScopeKind.Account, fallbackId);
        }
        else if (_scope.Kind == AccountScopeKind.Account
                 && !PlaidAccounts.Any(a => a.PlaidAccountId == _scope.AccountId))
        {
            var fallbackId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
            _scope = fallbackId is null
                ? new AccountScope(AccountScopeKind.All)
                : new AccountScope(AccountScopeKind.Account, fallbackId);
        }

        _selectedAccountId = _scope.Kind == AccountScopeKind.Account ? _scope.AccountId : null;
        TransactionState.SelectedAccountId = ScopeSelectionKey;


        await RefreshSelectedAccountDataAsync(ct);
        IsInitialLoading = false;
        await InvokeAsync(StateHasChanged);
    }

    // ── DataProviders ────────────────────────────────────────────────────────
    protected Task<DataTableResult<DailyAggregate>> FetchDailyAggregatesAsync(DataTableRequest req)
    {
        var page = DailyAggregates.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<DailyAggregate>(page, DailyAggregates.Count));
    }

    protected Task<DataTableResult<Transaction>> FetchTransactionsAsync(DataTableRequest req)
    {
        // Page from in-memory filtered list
        var page = _filteredTransactions.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<Transaction>(page, _filteredTransactions.Count));
    }

    // ── Account selection ───────────────────────────────────────────────────
    private async Task OnAccountSelected(string? accountId)
    {
        var cts = GetNewCts();
        await RefreshSelectedAccountDataAsync(cts.Token);
        if (_tableRef is not null)
            await _tableRef.ResetAsync();
        if (_dailyTableRef is not null)
            await _dailyTableRef.ResetAsync();
        StateHasChanged();
    }

    // ── Account display ─────────────────────────────────────────────────────
    private async Task OnAccountSelectedFromSheet(string? selectionKey)
    {
        _scope = ParseScope(selectionKey);
        _selectedAccountId = _scope.Kind == AccountScopeKind.Account ? _scope.AccountId : null;
        TransactionState.SelectedAccountId = ScopeSelectionKey;
        await OnAccountSelected(_selectedAccountId);
    }


    protected string ResolveAccountName(Transaction t)
    {
        if (string.IsNullOrEmpty(t.SubDescription))
            return "—";

        return _accountById.TryGetValue(t.SubDescription, out var name) ? name : t.SubDescription;
    }

    protected static string FormatSubcategoryDisplay(Transaction t)
    {
        var subcategory = t.DetailedCategory ?? t.RawDetailedCategory;
        if (string.IsNullOrWhiteSpace(subcategory))
            return "—";

        var category = t.Category?.Trim();
        if (string.IsNullOrWhiteSpace(category))
            return subcategory;

        if (!subcategory.StartsWith(category, StringComparison.OrdinalIgnoreCase))
            return subcategory;

        var trimmed = subcategory[category.Length..].TrimStart(' ', '-', ':', '/');
        return string.IsNullOrWhiteSpace(trimmed) ? subcategory : trimmed;
    }

    private async Task RefreshAccountViewAsync(CancellationToken ct = default)
    {
        if (_scope.Kind == AccountScopeKind.Account && string.IsNullOrWhiteSpace(_scope.AccountId))
        {
            _debitCreditSeries = [];
            ChartLabels = [];
            ChartDebit  = [];
            ChartCredit = [];
            DailyAggregates = [];
            _allTransactions = [];
            _filteredTransactions = [];
            return;
        }

        var userId = await UserContext.GetCurrentUserIdAsync();

        if (_scope.Kind == AccountScopeKind.Account)
        {
            var accountId = _scope.AccountId!;
            _debitCreditSeries = await TransactionOrchestrator.GetDebitCreditSeriesAsync(userId, accountId, ct);
            DailyAggregates = await TransactionOrchestrator.GetDailyAggregatesAsync(userId, accountId, ct);
            _allTransactions = await TransactionService.GetForAccountAsync(userId, accountId, ct);
        }
        else
        {
            var allTransactions = await TransactionService.GetAllOrderedAsync(userId, ct);
            var scopedTransactions = ApplyScopeTypeFilter(allTransactions)
                .OrderBy(t => t.Date)
                .ThenBy(t => t.Id)
                .ToList();

            _debitCreditSeries = BuildDebitCreditSeries(scopedTransactions);
            DailyAggregates = BuildDailyAggregates(scopedTransactions);
            _allTransactions = scopedTransactions;
        }

        RebuildChartSeries();
        BuildCategoryTree();
        ReapplyFilter();
    }
    // ── Add Transaction dialog ───────────────────────────────────────────────
    /*
    protected async Task ShowAddTransactionDialogAsync()
    {
        var dialogRef = DialogService.Show<AddTransactionDialog>("Add Transaction");
        var result = await dialogRef.Result;

        if (!result.Cancelled && result.Data is Transaction t)
        {
            await TransactionService.AddAsync(t);
            await RefreshTotalsAsync();
            await RefreshAccountViewAsync();
            await _tableRef.ResetAsync();
        }
    }

    protected async Task BeginEdit(Transaction t)
    {
        var parameters = new DialogParameters
        {
            { nameof(EditTransactionDialog.Transaction), t }
        };
        var dialogRef = DialogService.Show<EditTransactionDialog>("Edit Transaction", parameters);
        var result = await dialogRef.Result;

        if (result.Data is Transaction updated)
        {
            t.Date        = updated.Date;
            t.Description = updated.Description;
            t.Merchant    = updated.Merchant;
            t.Category    = updated.Category;
            t.Type        = updated.Type;
            t.Amount      = updated.Amount;
            t.Balance     = updated.Balance;
            await TransactionService.UpdateAsync(t);
            await RefreshTotalsAsync();
            await RefreshAccountViewAsync();
            await _tableRef.ResetAsync();
        }
    }
     */

    protected async Task DeleteTransactionAsync(int id)
    {
        await TransactionService.DeleteAsync(id);
        await RefreshTotalsAsync();
        await RefreshAccountViewAsync();
        await _tableRef.ResetAsync();
    }

    // ── Search and Filtering ─────────────────────────────────────────────
    protected void OnSearchInput(ChangeEventArgs e)
    {
        _searchQuery = e.Value?.ToString() ?? string.Empty;
        TransactionState.SearchQuery = _searchQuery;
        ReapplyFilter();
    }

    private void ReapplyFilter()
    {
        var options = new TransactionFilterOptions
        {
            SearchQuery = _searchQuery,
            DateFrom = _filterDateFromValue,
            DateTo = _filterDateToValue,
            DetailedCategories = _filterDetailedCategories,
            AmountMin = _filterAmountMin,
            AmountMax = _filterAmountMax,
            Type = ScopedTypeFilter ?? _filterType,
            Pending = _filterPending,
            Channels = _filterChannels
        };

        _filteredTransactions = TransactionFilterService.Apply(_allTransactions, options)
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();

        _ = _tableRef?.ResetAsync();
    }

    private void ResetFilters()
    {
        _searchQuery = "";
        TransactionState.SearchQuery = _searchQuery;
        _filterDateFromValue = null;
        _filterDateToValue = null;
        _filterDatePreset = null;
        _filterDetailedCategories = [];
        _filterAmountMin = null;
        _filterAmountMax = null;
        _filterType = null;
        _filterPending = null;
        _filterChannels = [];
        // Reset tree state
        if (_categoryTreeNodes.Count > 0)
            ResetTreeSelection(_categoryTreeNodes);
    }

    protected void ClearFilters()
    {
        ResetFilters();
        ReapplyFilter();
    }

    protected void ApplyDatePreset(string preset)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        (_filterDateFromValue, _filterDateToValue) = preset switch
        {
            "Today" => (today, today),
            "This Week" => (today.AddDays(-(int)today.DayOfWeek), today),
            "This Month" => (new DateOnly(today.Year, today.Month, 1), today),
            "Last 30 Days" => (today.AddDays(-30), today),
            "Last 3 Months" => (today.AddMonths(-3), today),
            _ => (_filterDateFromValue, _filterDateToValue)
        };
        _filterDatePreset = preset;
        ReapplyFilter();
    }

    protected void OnDateRangeChanged()
    {
        _filterDatePreset = null; // Clear preset when manually picking dates
        ReapplyFilter();
        _ = RefreshRangeTotalsAsync(CancellationToken);
    }

    protected void OnTabChanged(string tabValue)
    {
        ActiveTab = tabValue;
    }

    protected string GetTabTriggerClass(string tabValue)
    {
        var isActive = ActiveTab == tabValue;
        var baseClasses = "inline-flex items-center justify-center whitespace-nowrap rounded-md px-3 py-1 text-sm font-medium transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50 duration-150 hover:text-foreground";
        var activeClasses = isActive ? "bg-background text-foreground shadow-sm" : "";
        return $"{baseClasses} {activeClasses}".Trim();
    }
    
    protected void OnCategorySelectionChanged(List<string> selectedKeys)
    {
        _filterDetailedCategories = selectedKeys;
        ReapplyFilter();
    }

    protected void OnTypeRadioChanged(string? type)
    {
        _filterType = type;
        ReapplyFilter();
    }

    protected void OnPendingRadioChanged(string value)
    {
        _filterPending = value switch
        {
            "" => null,
            "pending" => true,
            "settled" => false,
            _ => null
        };
        ReapplyFilter();
    }

    protected void OnChannelToggle(string channel)
    {
        if (_filterChannels.Contains(channel))
            _filterChannels.Remove(channel);
        else
            _filterChannels.Add(channel);
        ReapplyFilter();
    }

    protected void OnAmountMinChanged(ChangeEventArgs e)
    {
        _filterAmountMin = decimal.TryParse(e.Value?.ToString(), out var val) ? val : null;
        ReapplyFilter();
    }

    protected void OnAmountMaxChanged(ChangeEventArgs e)
    {
        _filterAmountMax = decimal.TryParse(e.Value?.ToString(), out var val) ? val : null;
        ReapplyFilter();
    }

    // ── Plaid sync ───────────────────────────────────────────────────────────
    protected async Task SyncPlaidTransactionsAsync()
    {
        if (IsSyncing) return;
        IsSyncing = true;
        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;
            var userId = await UserContext.GetCurrentUserIdAsync();
            LastSyncInfo = await PlaidTransactionSyncService.SyncTransactionsAsync(userId, trigger: "Manual", ct);
            await RefreshPlaidAccountsAsync(userId, ct);

            // Keep selection valid after sync
            if (_scope.Kind == AccountScopeKind.Account
                && (string.IsNullOrWhiteSpace(_scope.AccountId)
                    || !PlaidAccounts.Any(a => a.PlaidAccountId == _scope.AccountId)))
            {
                var fallbackId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
                _scope = fallbackId is null
                    ? new AccountScope(AccountScopeKind.All)
                    : new AccountScope(AccountScopeKind.Account, fallbackId);
            }

            _selectedAccountId = _scope.Kind == AccountScopeKind.Account ? _scope.AccountId : null;
            TransactionState.SelectedAccountId = ScopeSelectionKey;

            await RefreshSelectedAccountDataAsync(ct);
            await _tableRef.ResetAsync();
        }
        finally
        {
            IsSyncing = false;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private async Task RefreshPlaidAccountsAsync(Guid userId, CancellationToken ct = default)
    {
        PlaidAccounts = await PlaidAccountService.GetLinkedAccountsAsync(userId, ct);
        _accountById = PlaidAccounts.ToDictionary(
            a => a.PlaidAccountId,
            a => a.Mask is not null ? $"{a.Name} ••{a.Mask}" : a.Name);
    }

    private async Task RefreshSelectedAccountDataAsync(CancellationToken ct = default)
    {
        // Blazor Server scopes DbContext per circuit; parallel EF calls on the same scope cause concurrency exceptions.
        await RefreshTotalsAsync(ct);
        await RefreshAccountViewAsync(ct);
    }

    private async Task RefreshTotalsAsync(CancellationToken ct = default)
    {
        await RefreshRangeTotalsAsync(ct);
    }

    private async Task RefreshRangeTotalsAsync(CancellationToken ct = default)
    {
        var userId = await UserContext.GetCurrentUserIdAsync();
        var totals = await TransactionService.GetTotalsAsync(userId, ScopedAccountId, _rangeStart, _rangeEnd, ct);
        TotalSpending = totals.TotalSpending;
        TotalIncome = totals.TotalIncome;

        if (ScopedTypeFilter == "Outflow")
            TotalIncome = 0m;
        else if (ScopedTypeFilter == "Inflow")
            TotalSpending = 0m;

        RebuildChartSeries();
        StateHasChanged();
    }

    private void BuildCategoryTree()
    {
        var tree = new List<CategoryNode>();
        var detailedCategories = Enum.GetValues(typeof(PlaidDetailedCategory))
            .Cast<PlaidDetailedCategory>()
            .Where(c => c != PlaidDetailedCategory.Unknown)
            .ToList();

        var primaryCategories = Enum.GetValues(typeof(PlaidPrimaryCategory))
            .Cast<PlaidPrimaryCategory>()
            .Where(c => c != PlaidPrimaryCategory.Unknown)
            .ToList();

        foreach (var primary in primaryCategories)
        {
            var primaryEnumName = primary.ToString();
            var primaryPrefix = PascalToScreamingSnake(primaryEnumName);

            var parentNode = new CategoryNode
            {
                Key = primaryEnumName.ToLower(),
                Title = PrettyPrintPrimaryCategory(primaryEnumName),
                Children = [],
                IsExpanded = false,
                IsChecked = false
            };

            var matchingDetailed = detailedCategories
                .Where(c => c.ToString().StartsWith(primaryPrefix + "_"))
                .ToList();

            foreach (var detailed in matchingDetailed)
            {
                var detailedName = detailed.ToString();
                var subcategoryPart = detailedName.Substring(primaryPrefix.Length + 1);

                var childNode = new CategoryNode
                {
                    Key = detailedName,
                    Title = PrettyPrintCategory(subcategoryPart),
                    Children = [],
                    IsExpanded = false,
                    IsChecked = false
                };
                parentNode.Children.Add(childNode);
            }

            tree.Add(parentNode);
        }

        _categoryTreeNodes = tree;
    }

    private static string PascalToScreamingSnake(string input)
    {
        var result = new System.Text.StringBuilder();
        foreach (var ch in input)
        {
            if (char.IsUpper(ch) && result.Length > 0)
                result.Append('_');
            result.Append(char.ToUpper(ch));
        }
        return result.ToString();
    }

    private static string PrettyPrintPrimaryCategory(string enumName)
    {
        var parts = System.Text.RegularExpressions.Regex.Split(enumName, @"(?=[A-Z])");
        return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)).Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }

    private static string PrettyPrintCategory(string categoryString)
    {
        var parts = categoryString.Split('_');
        return string.Join(" ", parts.Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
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


    private async Task EnsureSearchPanelPinAsync()
    {
        const bool pin = false;
        if (!pin)
            return;
        try
        {
            _pinModule ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", "./js/containerPin.js");

            var initialized = await _pinModule.InvokeAsync<bool>(
                "initContainerPin",
                SearchPanelPinKey,
                "transactions-bottom-panel",
                "search-controls-slot",
                "search-controls-panel",
                50);

            _searchPanelPinInitialized = initialized;
        }
        catch
        {
            // Keep page functional if JS interop fails.
        }
    }

    private Task InspectTransactionAsync(Transaction transaction)
    {
        _selectedTransactionForInspection = transaction;
        
        var options = new SheetOptions
        {
            Side = SheetSide.Left,
            Size = "35vw"
        };
        var parameters = new SheetParameters
        {
            { nameof(TransactionInspectorDialog.Transaction), transaction },
            { nameof(SheetOptions), options }
        };

        SheetService.Show<TransactionInspectorDialog>(parameters);
        return Task.CompletedTask;
    }

    private Task OpenAppSourceSheetAsync()
    {
        var options = new SheetOptions
        {
            Side = SheetSide.Left,
            Size = "36rem"
        };
        var parameters = new SheetParameters
        {
            { nameof(AppSourceSheet.Accounts), PlaidAccounts },
            { nameof(AppSourceSheet.SelectedAccountId), ScopeSelectionKey },
            { nameof(AppSourceSheet.SelectedAccountIdChanged), EventCallback.Factory.Create<string?>(this, OnAccountSelectedFromSheet) },
            { nameof(SheetOptions), options }
        };

        SheetService.Show<AppSourceSheet>(parameters);
        return Task.CompletedTask;
    }

    private Transaction? _selectedTransactionForInspection;

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        
        if (_pinModule is not null)
        {
            try { await _pinModule.DisposeAsync(); }
            catch
            {
                // ignored
            }
        }
    }
}