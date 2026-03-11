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

namespace SmartFinances.Web.Pages.Dashboard.Transactions;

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

    // DataTable ref — used to reset to page 1 after search/sync/add
    private DataTable<Transaction> _tableRef = null!;
    private DataTable<DailyAggregate> _dailyTableRef = null!;

    private DateOnly _rangeStart = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    private DateOnly _rangeEnd   = DateOnly.FromDateTime(DateTime.Today);

    protected string? ActivePreset { get; private set; } = "1M";

    protected DateOnly? RangeStart
    {
        get => _rangeStart;
        set { _rangeStart = value ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1)); ActivePreset = null; _ = RefreshRangeTotalsAsync(); }
    }

    protected DateOnly? RangeEnd
    {
        get => _rangeEnd;
        set { _rangeEnd = value ?? DateOnly.FromDateTime(DateTime.Today); ActivePreset = null; _ = RefreshRangeTotalsAsync(); }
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
        _ = RefreshRangeTotalsAsync();
    }

    protected List<DailyPoint> BalanceSeries { get; set; } = [];

    protected List<DailyPoint> FilteredBalanceSeries =>
        BalanceSeries
            .Where(p => p.Date >= _rangeStart && p.Date <= _rangeEnd)
            .ToList();
    protected List<DailyAggregate> DailyAggregates { get; set; } = [];

    protected decimal TotalSpending { get; set; }
    protected decimal TotalIncome { get; set; }
    protected decimal NetSavings => TotalIncome - TotalSpending;

    protected LinkedAccountView? SelectedAccount =>
        PlaidAccounts.FirstOrDefault(a => a.PlaidAccountId == _selectedAccountId);

    protected bool IsPlaidLinked { get; set; }
    protected bool IsSyncing { get; set; }
    protected List<LinkedAccountView> PlaidAccounts { get; set; } = [];
    protected PlaidSyncInfo? LastSyncInfo { get; set; }
    protected int MaxPages { get; set; } = 5;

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
            TransactionState.SelectedAccountId = value;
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

    protected bool IsInitialLoading { get; private set; } = true;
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
    private string? _filterType;       // null = all, "Debit", "Credit"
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
        _searchQuery = TransactionState.SearchQuery;

        var userId = await UserContext.GetCurrentUserIdAsync();
        IsPlaidLinked = await PlaidAccountService.IsLinkedAsync(userId);
        if (IsPlaidLinked)
        {
            await RefreshPlaidAccountsAsync(userId);
            LastSyncInfo = await PlaidTransactionSyncService.GetLastSyncInfoAsync(userId);
        }

        // Restore previous account selection when possible; fallback to first account.
        var persistedAccountId = TransactionState.SelectedAccountId;
        _selectedAccountId = !string.IsNullOrWhiteSpace(persistedAccountId)
                             && PlaidAccounts.Any(a => a.PlaidAccountId == persistedAccountId)
            ? persistedAccountId
            : PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
        TransactionState.SelectedAccountId = _selectedAccountId;

        await RefreshSelectedAccountDataAsync();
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
        await RefreshSelectedAccountDataAsync();
        if (_tableRef is not null)
            await _tableRef.ResetAsync();
        if (_dailyTableRef is not null)
            await _dailyTableRef.ResetAsync();
        StateHasChanged();
    }

    // ── Account display ─────────────────────────────────────────────────────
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
            Type = _filterType,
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
            var userId = await UserContext.GetCurrentUserIdAsync();
            LastSyncInfo = await PlaidTransactionSyncService.SyncTransactionsAsync(userId, MaxPages);
            await RefreshPlaidAccountsAsync(userId);

            // Keep selection valid after sync
            if (_selectedAccountId is null || !PlaidAccounts.Any(a => a.PlaidAccountId == _selectedAccountId))
                _selectedAccountId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;
            TransactionState.SelectedAccountId = _selectedAccountId;

            await RefreshSelectedAccountDataAsync();
            await _tableRef.ResetAsync();
        }
        finally
        {
            IsSyncing = false;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private async Task RefreshPlaidAccountsAsync(Guid userId)
    {
        PlaidAccounts = await PlaidAccountService.GetLinkedAccountsAsync(userId);
        _accountById = PlaidAccounts.ToDictionary(
            a => a.PlaidAccountId,
            a => a.Mask is not null ? $"{a.Name} ••{a.Mask}" : a.Name);
    }

    private async Task RefreshSelectedAccountDataAsync()
    {
        // Blazor Server scopes DbContext per circuit; parallel EF calls on the same scope cause concurrency exceptions.
        await RefreshTotalsAsync();
        await RefreshAccountViewAsync();
    }

    private async Task RefreshTotalsAsync()
    {
        await RefreshRangeTotalsAsync();
    }

    private async Task RefreshRangeTotalsAsync()
    {
        var totals = await TransactionService.GetTotalsAsync(_selectedAccountId, _rangeStart, _rangeEnd);
        TotalSpending = totals.TotalSpending;
        TotalIncome = totals.TotalIncome;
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

    private async Task RefreshAccountViewAsync()
    {
        if (_selectedAccountId is null)
        {
            BalanceSeries = [];
            DailyAggregates = [];
            _allTransactions = [];
            _filteredTransactions = [];
            return;
        }

        BalanceSeries = await TransactionOrchestrator.GetDailySeriesAsync(_selectedAccountId);
        DailyAggregates = await TransactionOrchestrator.GetDailyAggregatesAsync(_selectedAccountId);
        _allTransactions = await TransactionService.GetForAccountAsync(_selectedAccountId);

        // Build category tree
        BuildCategoryTree();

        // Reapply existing filters from state against the refreshed account data.
        ReapplyFilter();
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

    private Transaction? _selectedTransactionForInspection;

    public async ValueTask DisposeAsync()
    {
        if (_pinModule is not null)
        {
            try
            {
                await _pinModule.InvokeVoidAsync("destroyContainerPin", SearchPanelPinKey);
                await _pinModule.DisposeAsync();
            }
            catch
            {
                // Ignore disposal failures during shutdown/navigation.
            }
        }
    }
}


















