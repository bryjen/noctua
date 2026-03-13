using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Sheet.Models;
using ShadcnBlazor.Components.Sheet.Services;
using SmartFinances.Web.Components;
using SmartFinances.Web.Components.Charts.DoughnutChart;
using SmartFinances.Web.Components.Sheets;
using SmartFinances.Web.Models;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.User.Context;
using SmartFinances.Web.Services.PageState;
using SmartFinances.Web.Services.Plaid;
using SmartFinances.Web.Services.Transactions;

namespace SmartFinances.Web.Pages.App;

public partial class Budget : ComponentBase, IAsyncDisposable
{
    [Inject]
    private BudgetService BudgetService { get; set; } = null!;

    [Inject]
    private TrackedBudgetService TrackedBudgetService { get; set; } = null!;

    [Inject]
    private TransactionService TransactionService { get; set; } = null!;

    [Inject]
    private ISheetService SheetService { get; set; } = null!;

    [Inject]
    private PlaidAccountService PlaidAccountService { get; set; } = null!;

    [Inject]
    private IUserContext UserContext { get; set; } = null!;

    [Inject]
    private BudgetStateService BudgetState { get; set; } = null!;

    protected int Month
    {
        get => BudgetState.Month;
        set => BudgetState.Month = value;
    }

    protected int Year
    {
        get => BudgetState.Year;
        set => BudgetState.Year = value;
    }

    protected bool IsLoading { get; set; }
    protected string? ErrorMessage { get; set; }

    protected List<TrackedBudgetService.TrackedBudgetViewModel> TrackedBudgets { get; set; } = [];
    
    private CancellationTokenSource? _cts;
    private CancellationToken CancellationToken => _cts?.Token ?? default;
    
    private CancellationTokenSource GetNewCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        return _cts;
    }
    protected BudgetService.BudgetMonthRange? MonthRange { get; set; }
    protected List<CategorySection> CategorySections { get; set; } = [];

    protected string ActiveTab
    {
        get => BudgetState.ActiveTab;
        set => BudgetState.ActiveTab = value;
    }

    protected string ActiveView
    {
        get => BudgetState.ActiveView;
        set => BudgetState.ActiveView = value;
    }

    protected string? SelectedCategory
    {
        get => BudgetState.SelectedCategory;
        set => BudgetState.SelectedCategory = value;
    }

    protected bool IsCategoryTransactionsLoading { get; set; }
    protected List<Transaction> SelectedCategoryTransactions { get; set; } = [];
    protected DataTable<Transaction>? _selectedCategoryTableRef;

    protected IReadOnlyList<DoughnutChartSlice> SubcategoryChartData { get; set; } = [];

    protected DoughnutChartSelection? SelectedSubcategory
    {
        get => BudgetState.SelectedSubcategory;
        set => BudgetState.SelectedSubcategory = value;
    }

    private Dictionary<string, string> _accountById = [];

    protected string CurrentMonthLabel =>
        new DateOnly(Year, Month, 1).ToString("MMMM yyyy");

    protected override async Task OnInitializedAsync()
    {
        // Subscribe to state changes to trigger re-renders
        BudgetState.MonthChanged += StateHasChanged;
        BudgetState.YearChanged += StateHasChanged;
        BudgetState.CategoryChanged += StateHasChanged;
        BudgetState.SubcategoryChanged += StateHasChanged;

        await LoadAsync();
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();

        // Unsubscribe from events
        BudgetState.MonthChanged -= StateHasChanged;
        BudgetState.YearChanged -= StateHasChanged;
        BudgetState.CategoryChanged -= StateHasChanged;
        BudgetState.SubcategoryChanged -= StateHasChanged;

        await ValueTask.CompletedTask;
    }

    protected async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        CategorySections = [];
        TrackedBudgets = [];
        SelectedCategoryTransactions = [];
        SubcategoryChartData = [];

        try
        {
            var cts = GetNewCts();
            var ct = cts.Token;

            // Load all Plaid accounts for account name mapping
            var userId = await UserContext.GetCurrentUserIdAsync();
            var plaidAccounts = await PlaidAccountService.GetLinkedAccountsAsync(userId, ct);
            _accountById = plaidAccounts.ToDictionary(
                a => a.PlaidAccountId,
                a => $"{a.Name} ({a.Mask})"
            );

            MonthRange = BudgetService.GetMonthRange(Month, Year);

            var categories = await BudgetService.GetCategorySpendAsync(userId, Month, Year);
            CategorySections = [];
            foreach (var category in categories)
            {
                var subcategories = await BudgetService.GetSubcategorySpendAsync(userId, Month, Year, category.Category);
                CategorySections.Add(new CategorySection(category, subcategories));
            }

            // Load tracked budgets for this month
            TrackedBudgets = await TrackedBudgetService.GetViewModelsAsync(
                userId, Month, Year, categories, ct);

            // Restore previously selected category if it still exists in this month's data
            if (SelectedCategory is not null)
            {
                var categoryExists = CategorySections.Any(s =>
                    string.Equals(s.Category.Category, SelectedCategory, StringComparison.OrdinalIgnoreCase));

                if (categoryExists)
                {
                    // Reload transactions for the selected category
                    await LoadCategoryTransactionsAsync(SelectedCategory, ct);
                }
                else
                {
                    // Category doesn't exist in this month, clear the selection
                    BudgetState.ClearSelection();
                }
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            MonthRange = null;
            CategorySections = [];
            TrackedBudgets = [];
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task LoadCategoryTransactionsAsync(string category, CancellationToken ct = default)
    {
        IsCategoryTransactionsLoading = true;
        try
        {
            var userId = await UserContext.GetCurrentUserIdAsync();
            if (MonthRange == null) return;
            var transactions = await TransactionService.GetForDateRangeAsync(userId, MonthRange.Start, MonthRange.End, accountId: null, ct: ct);
            var normalizedSelectedCategory = NormalizeCategory(category);

            SelectedCategoryTransactions = transactions
                .Where(IsBudgetDebit)
                .Where(t => NormalizeCategory(t.Category) == normalizedSelectedCategory)
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .ToList();

            // Load subcategory breakdown
            var subcategories = await BudgetService.GetSubcategorySpendAsync(userId, Month, Year, category);
            SubcategoryChartData = subcategories
                .Where(s => s.Spent > 0)
                .Select((s, idx) => new DoughnutChartSlice(
                    StripParentCategoryPrefix(category, s.Subcategory),
                    s.Spent,
                    $"var(--chart-{(idx % 5) + 1})"
                ))
                .ToList();

            if (_selectedCategoryTableRef is not null)
                await _selectedCategoryTableRef.ResetAsync();
        }
        finally
        {
            IsCategoryTransactionsLoading = false;
        }
    }
    
    protected Task OnMonthChanged(int month)
    {
        Month = Math.Clamp(month, 1, 12);
        return Task.CompletedTask;
    }

    protected async Task OnYearChanged(int year)
    {
        Year = Math.Clamp(year, 1900, 9999);
        BudgetState.ClearSelection();
        await LoadAsync();
    }

    protected async Task PreviousMonthAsync()
    {
        if (Month == 1)
        {
            Month = 12;
            Year--;
        }
        else
        {
            Month--;
        }
        BudgetState.ClearSelection();
        await LoadAsync();
    }

    protected async Task NextMonthAsync()
    {
        if (IsNextMonthDisabled())
            return;

        if (Month == 12)
        {
            Month = 1;
            Year++;
        }
        else
        {
            Month++;
        }
        BudgetState.ClearSelection();
        await LoadAsync();
    }

    protected bool IsNextMonthDisabled()
    {
        var today = DateTime.Today;
        return Year == today.Year && Month == today.Month;
    }

    protected async Task SelectCategoryAsync(string category)
    {
        if (IsLoading || IsCategoryTransactionsLoading)
            return;

        if (MonthRange is null)
            MonthRange = BudgetService.GetMonthRange(Month, Year);

        // Check if this is a toggle-off (clicking the same category)
        if (string.Equals(SelectedCategory, category, StringComparison.OrdinalIgnoreCase))
        {
            BudgetState.ClearSelection();
            SelectedCategoryTransactions = [];
            SubcategoryChartData = [];
            return;
        }

        // Set the new category and clear subcategory
        BudgetState.SelectedCategory = category;
        BudgetState.SelectedSubcategory = null;
        SelectedCategoryTransactions = [];
        SubcategoryChartData = [];

        // Load transactions and chart data
        await LoadCategoryTransactionsAsync(category, CancellationToken);
    }

    protected bool IsCategorySelected(string category) =>
        string.Equals(SelectedCategory, category, StringComparison.OrdinalIgnoreCase);

    protected Task<DataTableResult<Transaction>> FetchSelectedCategoryTransactionsAsync(DataTableRequest req)
    {
        var ordered = req.SortColumn switch
        {
            "Date" when req.SortDescending => SelectedCategoryTransactions.OrderBy(t => t.Date).ThenBy(t => t.Id),
            "Date" => SelectedCategoryTransactions.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id),
            "Description" when req.SortDescending => SelectedCategoryTransactions.OrderByDescending(t => t.Description),
            "Description" => SelectedCategoryTransactions.OrderBy(t => t.Description),
            "Amount" when req.SortDescending => SelectedCategoryTransactions.OrderByDescending(t => t.Amount),
            "Amount" => SelectedCategoryTransactions.OrderBy(t => t.Amount),
            "Account" when req.SortDescending => SelectedCategoryTransactions.OrderByDescending(t => t.SubDescription),
            "Account" => SelectedCategoryTransactions.OrderBy(t => t.SubDescription),
            "Subcategory" when req.SortDescending => SelectedCategoryTransactions.OrderByDescending(t => t.DetailedCategory ?? t.RawDetailedCategory),
            "Subcategory" => SelectedCategoryTransactions.OrderBy(t => t.DetailedCategory ?? t.RawDetailedCategory),
            _ => SelectedCategoryTransactions.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id)
        };

        var list = ordered.ToList();
        var page = list.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<Transaction>(page, list.Count));
    }

    protected static string GetTabTriggerClass(string tabValue, string? activeTab = null)
    {
        var isActive = tabValue == activeTab;
        var baseClasses = "inline-flex items-center justify-center whitespace-nowrap rounded-md px-3 py-1 text-sm font-medium transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50 duration-150 hover:text-foreground";
        var activeClasses = isActive ? "bg-background text-foreground shadow-sm" : "";
        return $"{baseClasses} {activeClasses}".Trim();
    }

    protected string GetTabTriggerClass(string tabValue) => GetTabTriggerClass(tabValue, ActiveTab);
    protected string GetViewTriggerClass(string tabValue) => GetTabTriggerClass(tabValue, ActiveView);

    protected static string GetCategoryCode(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return "N/A";

        var letters = new string(category.Where(char.IsLetterOrDigit).ToArray());
        if (letters.Length == 0)
            return "N/A";

        return letters.Length <= 3
            ? letters.ToUpperInvariant()
            : letters[..3].ToUpperInvariant();
    }

    protected string ResolveAccountName(Transaction t)
    {
        if (string.IsNullOrWhiteSpace(t.SubDescription))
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

    protected static string StripParentCategoryPrefix(string parentCategory, string subcategory)
    {
        if (string.IsNullOrWhiteSpace(parentCategory) || string.IsNullOrWhiteSpace(subcategory))
            return subcategory;

        if (!subcategory.StartsWith(parentCategory, StringComparison.OrdinalIgnoreCase))
            return subcategory;

        var trimmed = subcategory[parentCategory.Length..].TrimStart(' ', '-', ':', '/');
        return string.IsNullOrWhiteSpace(trimmed) ? subcategory : trimmed;
    }

    private static bool IsBudgetDebit(Transaction t) =>
        t.Amount > 0;

    private static string NormalizeCategory(string? category) =>
        string.IsNullOrWhiteSpace(category) ? "Uncategorized" : category.Trim();

    protected Task OnSubcategorySliceSelected(DoughnutChartSelection? selection)
    {
        BudgetState.SelectedSubcategory = selection;
        return Task.CompletedTask;
    }

    private Transaction? _selectedTransactionForInspection;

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

    protected async Task OpenAddBudgetSheetAsync()
    {
        var categories = CategorySections
            .Select(s => s.Category.Category)
            .OrderBy(c => c)
            .ToList();

        var userId = await UserContext.GetCurrentUserIdAsync();

        var options = new SheetOptions
        {
            Size = "420px"
        };

        Func<string, decimal, Task> onConfirm = async (category, limit) =>
        {
            await TrackedBudgetService.AddAsync(userId, category, Month, Year, limit);
            // Reload tracked budgets after adding
            var spend = CategorySections.Select(s => s.Category).ToList();
            TrackedBudgets = await TrackedBudgetService.GetViewModelsAsync(userId, Month, Year, spend);
            await InvokeAsync(StateHasChanged);
        };

        var parameters = new SheetParameters
        {
            { nameof(AddBudgetSheet.Categories), categories },
            { nameof(AddBudgetSheet.OnConfirm), onConfirm },
            { nameof(SheetOptions), options }
        };

        SheetService.Show<AddBudgetSheet>(parameters);
    }

    protected async Task DeleteTrackedBudgetAsync(Guid id)
    {
        await TrackedBudgetService.DeleteAsync(id);
        var userId = await UserContext.GetCurrentUserIdAsync();
        var spend = CategorySections.Select(s => s.Category).ToList();
        TrackedBudgets = await TrackedBudgetService.GetViewModelsAsync(userId, Month, Year, spend);
        StateHasChanged();
    }

    protected bool IsTransactionInSelectedSubcategory(Transaction t)
    {
        if (SelectedSubcategory == null)
            return false;

        var transactionSubcategory = StripParentCategoryPrefix(
            SelectedCategory ?? "",
            t.DetailedCategory ?? t.RawDetailedCategory ?? ""
        );

        return string.Equals(transactionSubcategory, SelectedSubcategory.Name,
            StringComparison.OrdinalIgnoreCase);
    }

    protected string GenerateHighlightedRowsCss()
    {
        if (SelectedSubcategory == null || SelectedCategoryTransactions.Count == 0)
            return string.Empty;

        var matchingIndices = SelectedCategoryTransactions
            .Select((t, idx) => IsTransactionInSelectedSubcategory(t) ? idx + 1 : -1)
            .Where(idx => idx > 0)
            .ToList();

        if (matchingIndices.Count == 0)
            return string.Empty;

        var selectors = string.Join(",\n", matchingIndices.Select(idx => $"tbody tr:nth-child({idx})"));
        return $@"{selectors} {{
                    background: oklch(from var(--primary) l c h / 0.1);
                    border-left: 2px solid var(--primary);
                }}";
    }

    protected sealed record CategorySection(
        BudgetService.CategorySpend Category,
        List<BudgetService.SubcategorySpend> Subcategories);
}







