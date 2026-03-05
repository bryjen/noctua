using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Dialog;
using ShadcnBlazor.Components.Dialog.Models;
using ShadcnBlazor.Components.Dialog.Services;
using ShadcnBlazor.Components.Select;
using SmartFinances.Web.Models;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.Plaid;
using SmartFinances.Web.Components;
using SmartFinances.Web.Pages.Core.Transactions.Dialogs;

namespace SmartFinances.Web.Pages.Core.Transactions;

public partial class Overview : ComponentBase
{
    [Inject] private TransactionService TransactionService { get; set; } = null!;
    [Inject] private TransactionOrchestrator TransactionOrchestrator { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private PlaidLinkService PlaidLinkService { get; set; } = null!;
    [Inject] private ICurrentUserService CurrentUserService { get; set; } = null!;
    [Inject] private IDialogService DialogService { get; set; } = null!;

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
    protected string SearchQuery { get; set; } = string.Empty;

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
            _ = OnAccountSelected(value);
        }
    }

    protected string _activeTab = "transactions";

    // ── Column visibility ─────────────────────────────────────────────────────
    private IReadOnlyList<string> _visibleColumns = ["date", "description", "account", "type", "amount", "balance"];

    protected bool ColVisible(string key) => _visibleColumns.Contains(key);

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
        new("payment_channel", "Payment Channel"),
        new("pending",         "Pending"),
    ];

    protected override async Task OnInitializedAsync()
    {
        var userId = await CurrentUserService.GetCurrentUserIdAsync();
        IsPlaidLinked = await PlaidLinkService.IsLinkedAsync(userId);
        if (IsPlaidLinked)
        {
            await RefreshPlaidAccountsAsync(userId);
            LastSyncInfo = await PlaidLinkService.GetLastSyncInfoAsync(userId);
        }

        // Select first account by default
        _selectedAccountId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;

        await RefreshTotalsAsync();
        await RefreshAccountViewAsync();
    }

    // ── DataProviders ────────────────────────────────────────────────────────
    protected Task<DataTableResult<DailyAggregate>> FetchDailyAggregatesAsync(DataTableRequest req)
    {
        var page = DailyAggregates.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<DailyAggregate>(page, DailyAggregates.Count));
    }

    protected async Task<DataTableResult<Transaction>> FetchTransactionsAsync(DataTableRequest req)
    {
        var items = await TransactionService.GetPageAsync(
            skip: req.Page * req.PageSize,
            take: req.PageSize,
            searchQuery: SearchQuery.Trim(),
            sortColumn: req.SortColumn,
            sortDescending: req.SortDescending,
            accountId: _selectedAccountId);

        var total = await TransactionService.GetCountAsync(SearchQuery.Trim(), _selectedAccountId);

        return new DataTableResult<Transaction>(items, total);
    }

    // ── Account selection ───────────────────────────────────────────────────
    private async Task OnAccountSelected(string? accountId)
    {
        await RefreshAccountViewAsync();
        await RefreshTotalsAsync();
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

    // ── Add Transaction dialog ───────────────────────────────────────────────
    protected DateTime NewDate { get; set; } = DateTime.Today;
    protected string NewDescription { get; set; } = string.Empty;
    protected string NewMerchant { get; set; } = string.Empty;
    protected string NewCategory { get; set; } = string.Empty;
    protected string NewType { get; set; } = "Debit";
    protected decimal NewAmount { get; set; }
    protected decimal NewBalance { get; set; }


    protected async Task SaveTransaction()
    {
        await TransactionService.AddAsync(new Transaction
        {
            Date = NewDate,
            Description = NewDescription,
            Merchant = string.IsNullOrWhiteSpace(NewMerchant) ? null : NewMerchant,
            Category = string.IsNullOrWhiteSpace(NewCategory) ? null : NewCategory,
            Type = NewType,
            Amount = NewAmount,
            Balance = NewBalance,
        });

        await RefreshTotalsAsync();
        await RefreshAccountViewAsync();
        await _tableRef.ResetAsync();
    }

    protected async Task BeginEdit(Transaction t)
    {
        var parameters = new DialogParameters
        {
            { nameof(EditTransactionDialog.Transaction), t }
        };
        var dialogRef = DialogService.Show<EditTransactionDialog>("Edit Transaction", parameters);
        var result = await dialogRef.Result;

        if (!result.Cancelled)
        {
            await TransactionService.UpdateAsync(new Transaction
            {
                Id             = t.Id,
                Date           = t.Date,
                Description    = t.Description,
                Merchant       = string.IsNullOrWhiteSpace(t.Merchant) ? null : t.Merchant,
                Category       = string.IsNullOrWhiteSpace(t.Category) ? null : t.Category,
                Type           = t.Type,
                Amount         = t.Amount,
                Balance        = t.Balance,
                SubDescription = t.SubDescription,
            });

            await RefreshTotalsAsync();
            await RefreshAccountViewAsync();
            await _tableRef.ResetAsync();
        }
    }

    protected async Task DeleteTransactionAsync(int id)
    {
        await TransactionService.DeleteAsync(id);
        await RefreshTotalsAsync();
        await RefreshAccountViewAsync();
        await _tableRef.ResetAsync();
    }

    // ── Search ───────────────────────────────────────────────────────────────
    protected async Task OnSearchInput(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
        await _tableRef.ResetAsync();
    }

    // ── Plaid sync ───────────────────────────────────────────────────────────
    protected async Task SyncPlaidTransactionsAsync()
    {
        if (IsSyncing) return;
        IsSyncing = true;
        try
        {
            var userId = await CurrentUserService.GetCurrentUserIdAsync();
            LastSyncInfo = await PlaidLinkService.SyncTransactionsAsync(userId, MaxPages);
            await RefreshPlaidAccountsAsync(userId);

            // Keep selection valid after sync
            if (_selectedAccountId is null || !PlaidAccounts.Any(a => a.PlaidAccountId == _selectedAccountId))
                _selectedAccountId = PlaidAccounts.FirstOrDefault()?.PlaidAccountId;

            await RefreshTotalsAsync();
            await RefreshAccountViewAsync();
            await _tableRef.ResetAsync();
        }
        finally
        {
            IsSyncing = false;
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private async Task RefreshPlaidAccountsAsync(int userId)
    {
        PlaidAccounts = await PlaidLinkService.GetLinkedAccountsAsync(userId);
        _accountById = PlaidAccounts.ToDictionary(
            a => a.PlaidAccountId,
            a => a.Mask is not null ? $"{a.Name} ••{a.Mask}" : a.Name);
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

    private async Task RefreshAccountViewAsync()
    {
        if (_selectedAccountId is null)
        {
            BalanceSeries = [];
            DailyAggregates = [];
            return;
        }

        BalanceSeries = await TransactionOrchestrator.GetDailySeriesAsync(_selectedAccountId);
        DailyAggregates = await TransactionOrchestrator.GetDailyAggregatesAsync(_selectedAccountId);
    }
}
