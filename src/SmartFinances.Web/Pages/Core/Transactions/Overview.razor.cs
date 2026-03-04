using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Web.Models;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Pages.Core.Transactions;

public partial class Overview : ComponentBase
{
    [Inject] private TransactionService TransactionService { get; set; } = null!;
    [Inject] private NavigationManager NavigationManager { get; set; } = null!;
    [Inject] private PlaidLinkService PlaidLinkService { get; set; } = null!;
    [Inject] private ICurrentUserService CurrentUserService { get; set; } = null!;

    protected const string InputClass =
        "h-9 w-full rounded-md border border-border bg-background px-3 text-sm text-foreground " +
        "placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring";

    // DataTable ref — used to reset to page 1 after search/sync/add
    private DataTable<Transaction> _tableRef = null!;

    protected List<BalancePoint> BalanceSeries { get; set; } = [];
    protected string SearchQuery { get; set; } = string.Empty;

    protected decimal TotalSpending { get; set; }
    protected decimal TotalIncome { get; set; }
    protected decimal NetSavings => TotalIncome - TotalSpending;

    protected bool IsPlaidLinked { get; set; }
    protected bool IsSyncing { get; set; }
    protected List<LinkedAccountView> PlaidAccounts { get; set; } = [];

    // Account ID → display name lookup, built from PlaidAccounts
    private Dictionary<string, string> _accountById = [];

    protected override async Task OnInitializedAsync()
    {
        var userId = await CurrentUserService.GetCurrentUserIdAsync();
        IsPlaidLinked = await PlaidLinkService.IsLinkedAsync(userId);
        if (IsPlaidLinked)
            await RefreshPlaidAccountsAsync(userId);

        await RefreshTotalsAsync();
        await LoadChartDataAsync();
        // DataTable will call DataProvider on its own init
    }

    // ── DataProvider ────────────────────────────────────────────────────────
    protected async Task<DataTableResult<Transaction>> FetchTransactionsAsync(DataTableRequest req)
    {
        var items = await TransactionService.GetPageAsync(
            skip: req.Page * req.PageSize,
            take: req.PageSize,
            searchQuery: SearchQuery.Trim(),
            sortColumn: req.SortColumn,
            sortDescending: req.SortDescending);

        var total = await TransactionService.GetCountAsync(SearchQuery.Trim());

        return new DataTableResult<Transaction>(items, total);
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
        await LoadChartDataAsync();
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
            await PlaidLinkService.SyncTransactionsAsync(userId);
            await RefreshPlaidAccountsAsync(userId);
            await RefreshTotalsAsync();
            await LoadChartDataAsync();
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
        var totals = await TransactionService.GetTotalsAsync();
        TotalSpending = totals.TotalSpending;
        TotalIncome = totals.TotalIncome;
    }

    private async Task LoadChartDataAsync()
    {
        var all = await TransactionService.GetAllOrderedAsync();
        BalanceSeries = all
            .OrderBy(t => t.Date)
            .ThenBy(t => t.Id)
            .GroupBy(t => t.Date.Date)
            .Select(g => new BalancePoint(
                g.Key.ToString("MMM d"),
                (double)g.Last().Balance))
            .ToList();
    }

    protected sealed record BalancePoint(string Label, double Balance);
}
