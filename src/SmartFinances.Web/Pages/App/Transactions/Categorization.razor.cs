using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using ShadcnBlazor.Components.Sheet.Models;
using ShadcnBlazor.Components.Sheet.Services;
using SmartFinances.Web.Components;
using SmartFinances.Web.Components.Snackbar;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Transactions;
using SmartFinances.Web.Services.User.Context;

namespace SmartFinances.Web.Pages.App.Transactions;

public partial class Categorization : ComponentBase
{
    [Inject]
    private TransactionService TransactionService { get; set; } = null!;

    [Inject]
    private ISheetService SheetService { get; set; } = null!;

    [Inject]
    private IUserContext UserContext { get; set; } = null!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = null!;

    private DataTable<Transaction> _pendingTableRef = null!;

    protected bool IsInitialLoading { get; private set; } = true;
    private bool _initialLoadStarted;

    // Tab state
    private string _activeTab = "review";

    // All low/medium confidence transactions
    private List<Transaction> _allLowMediumTransactions = [];
    protected List<TransactionGroup> TransactionGroups { get; private set; } = [];

    // All pending transactions
    private List<Transaction> _allPendingTransactions = [];

    // Review tab state
    private string _searchQuery = "";
    private string _selectedConfidenceFilter = "";
    private string _expandedGroupKey = "";
    private string _selectedGroupKey = "";
    protected List<Transaction> _selectedGroupTransactions = [];
    private string? _selectedCategory = null;
    private string? _selectedDetailedCategory = null;
    private bool _isSavingGroup;

    // Transaction sheet state
    protected Transaction? _selectedTransaction = null;
    private string? _sheetSelectedCategory = null;
    private string? _sheetSelectedDetailedCategory = null;

    // Pending tab state
    private string _pendingSearchQuery = "";

    // Categories
    private List<PlaidPrimaryCategory> _primaryCategories =
    [
        PlaidPrimaryCategory.Income,
        PlaidPrimaryCategory.TransferIn,
        PlaidPrimaryCategory.TransferOut,
        PlaidPrimaryCategory.LoanPayments,
        PlaidPrimaryCategory.BankFees,
        PlaidPrimaryCategory.Entertainment,
        PlaidPrimaryCategory.FoodAndDrink,
        PlaidPrimaryCategory.GeneralMerchandise,
        PlaidPrimaryCategory.HomeImprovement,
        PlaidPrimaryCategory.Medical,
        PlaidPrimaryCategory.PersonalCare,
        PlaidPrimaryCategory.GeneralServices,
        PlaidPrimaryCategory.GovernmentAndNonProfit,
        PlaidPrimaryCategory.Transportation,
        PlaidPrimaryCategory.Travel,
        PlaidPrimaryCategory.RentAndUtilities
    ];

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
            await LoadTransactionsAsync();
        }
        finally
        {
            IsInitialLoading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task LoadTransactionsAsync()
    {
        var userId = await UserContext.GetCurrentUserIdAsync();
        var allTx = await TransactionService.GetAllOrderedAsync(userId);

        _allLowMediumTransactions = allTx
            .Where(t => t.ConfidenceLevel is Models.ConfidenceLevel.Low or Models.ConfidenceLevel.Medium)
            .ToList();

        _allPendingTransactions = allTx
            .Where(t => t.Pending)
            .ToList();

        ReapplyFilter();
    }

    protected void OnTabChanged(string tab)
    {
        _activeTab = tab;
    }

    private string GetTabButtonClass(string tab)
    {
        var baseClass = "inline-flex gap-1 items-center text-sm font-medium transition-all focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 disabled:pointer-events-none disabled:opacity-50 duration-150 rounded-md px-3 py-1 text-sm whitespace-nowrap cursor-pointer";
        return _activeTab == tab
            ? $"{baseClass} bg-background text-foreground"
            : $"{baseClass} bg-muted text-muted-foreground hover:text-foreground";
    }

    protected void OnSearchInput(ChangeEventArgs e)
    {
        _searchQuery = e.Value?.ToString() ?? string.Empty;
        ReapplyFilter();
    }

    protected void OnConfidenceFilterChanged()
    {
        ReapplyFilter();
    }

    private void ReapplyFilter()
    {
        var filtered = _allLowMediumTransactions
            .Where(t =>
            {
                // Confidence level filter
                if (!string.IsNullOrEmpty(_selectedConfidenceFilter))
                {
                    if (t.ConfidenceLevel?.ToString().ToLowerInvariant() != _selectedConfidenceFilter)
                        return false;
                }

                // Search filter
                if (!string.IsNullOrWhiteSpace(_searchQuery))
                {
                    var query = _searchQuery.ToLowerInvariant();
                    var matchesSearch = t.Description?.ToLowerInvariant().Contains(query) == true
                        || t.Merchant?.ToLowerInvariant().Contains(query) == true
                        || t.Category?.ToLowerInvariant().Contains(query) == true;

                    if (!matchesSearch)
                        return false;
                }

                return true;
            })
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();

        // Group by description and merchant
        TransactionGroups = filtered
            .GroupBy(t => new { t.Description, t.Merchant })
            .Select(g => new TransactionGroup
            {
                Description = g.Key.Description,
                Merchant = g.Key.Merchant,
                Count = g.Count(),
                TotalAmount = g.Sum(t => t.Amount),
                Transactions = g.ToList()
            })
            .OrderByDescending(g => g.Count)
            .ToList();

        // If the selected group is no longer present, clear it
        if (!string.IsNullOrEmpty(_selectedGroupKey) && !TransactionGroups.Any(g => $"{g.Description}|{g.Merchant}" == _selectedGroupKey))
        {
            ClearSelection();
        }
    }

    protected void ToggleGroup(TransactionGroup group)
    {
        var groupKey = $"{group.Description}|{group.Merchant}";
        if (_expandedGroupKey == groupKey)
        {
            _expandedGroupKey = "";
        }
        else
        {
            _expandedGroupKey = groupKey;
        }
    }

    protected void SelectGroup(TransactionGroup group)
    {
        var groupKey = $"{group.Description}|{group.Merchant}";
        _selectedGroupKey = groupKey;
        _selectedGroupTransactions = group.Transactions.ToList();
        _selectedCategory = null;
        _selectedDetailedCategory = null;
    }

    protected void ClearSelection()
    {
        _selectedGroupKey = "";
        _selectedGroupTransactions = [];
        _selectedCategory = null;
        _selectedDetailedCategory = null;
    }

    protected void OnCategoryChanged(string? category)
    {
        _selectedCategory = category;
        _selectedDetailedCategory = null;
        StateHasChanged();
    }

    protected async Task SaveGroupAsync()
    {
        if (_isSavingGroup || _selectedGroupTransactions.Count == 0 || _selectedCategory == null || _selectedDetailedCategory == null)
            return;

        _isSavingGroup = true;
        var groupTransactions = _selectedGroupTransactions.ToList();

        var snapshot = groupTransactions.ToDictionary(
            tx => tx.Id,
            tx => new
            {
                tx.Category,
                tx.DetailedCategory,
                tx.ConfidenceLevel
            });

        try
        {
            foreach (var tx in groupTransactions)
            {
                tx.Category = _selectedCategory;
                tx.DetailedCategory = _selectedDetailedCategory;
                tx.ConfidenceLevel = Models.ConfidenceLevel.ManuallySet;
                await TransactionService.UpdateAsync(tx);
            }

            _allLowMediumTransactions.RemoveAll(t => groupTransactions.Any(st => st.Id == t.Id));
            ClearSelection();
            ReapplyFilter();

            Snackbar.Add(
                $"Applied category to {groupTransactions.Count} transaction(s) at {DateTime.Now:HH:mm:ss}.",
                SnackbarSeverity.Success);
        }
        catch
        {
            var rollbackFailed = false;

            foreach (var tx in groupTransactions)
            {
                if (!snapshot.TryGetValue(tx.Id, out var original))
                {
                    continue;
                }

                tx.Category = original.Category;
                tx.DetailedCategory = original.DetailedCategory;
                tx.ConfidenceLevel = original.ConfidenceLevel;

                try
                {
                    await TransactionService.UpdateAsync(tx);
                }
                catch
                {
                    rollbackFailed = true;
                }
            }

            await LoadTransactionsAsync();
            ClearSelection();

            if (rollbackFailed)
            {
                Snackbar.Add(
                    $"Save failed and rollback was only partially successful at {DateTime.Now:HH:mm:ss}.",
                    SnackbarSeverity.Error,
                    options => options.RequireInteraction = true);
            }
            else
            {
                Snackbar.Add(
                    $"Save failed. Rolled back all changes (all-or-nothing) at {DateTime.Now:HH:mm:ss}.",
                    SnackbarSeverity.Warning,
                    options => options.RequireInteraction = true);
            }
        }
        finally
        {
            _isSavingGroup = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected void SelectTransaction(Transaction tx)
    {
        _selectedTransaction = tx;
        _sheetSelectedCategory = tx.Category ?? "";
        _sheetSelectedDetailedCategory = tx.DetailedCategory ?? "";
    }

    protected void CloseTransactionSheet()
    {
        _selectedTransaction = null;
        _sheetSelectedCategory = "";
        _sheetSelectedDetailedCategory = "";
    }

    protected async Task SaveTransactionAsync()
    {
        if (_selectedTransaction is null)
            return;

        // Update the transaction
        _selectedTransaction.Category = string.IsNullOrEmpty(_sheetSelectedCategory) ? null : _sheetSelectedCategory;
        _selectedTransaction.DetailedCategory = string.IsNullOrEmpty(_sheetSelectedDetailedCategory) ? null : _sheetSelectedDetailedCategory;
        await TransactionService.UpdateAsync(_selectedTransaction);

        // Remove from the list and refresh
        _allLowMediumTransactions.Remove(_selectedTransaction);
        ReapplyFilter();
        CloseTransactionSheet();

        await InvokeAsync(StateHasChanged);
    }

    private async Task InspectTransactionAsync(Transaction transaction)
    {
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
        await Task.CompletedTask;
    }


    // Pending transactions tab
    protected Task<DataTableResult<Transaction>> FetchPendingTransactionsAsync(DataTableRequest req)
    {
        var filtered = _allPendingTransactions
            .Where(t =>
            {
                if (!string.IsNullOrWhiteSpace(_pendingSearchQuery))
                {
                    var query = _pendingSearchQuery.ToLowerInvariant();
                    return t.Description?.ToLowerInvariant().Contains(query) == true
                        || t.Merchant?.ToLowerInvariant().Contains(query) == true
                        || t.Category?.ToLowerInvariant().Contains(query) == true;
                }
                return true;
            })
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();

        var page = filtered.Skip(req.Page * req.PageSize).Take(req.PageSize).ToList();
        return Task.FromResult(new DataTableResult<Transaction>(page, filtered.Count));
    }

    protected void OnPendingSearchInput(ChangeEventArgs e)
    {
        _pendingSearchQuery = e.Value?.ToString() ?? string.Empty;
        _ = _pendingTableRef?.ResetAsync();
    }

    private string GetCategoryPrefix(string primaryCategory)
    {
        if (!Enum.TryParse<PlaidPrimaryCategory>(primaryCategory, out var category))
            return "";

        return CategoryUtils.ToPlaidCode(category);
    }

    private string FormatEnumName(string enumName, string? prefixToRemove = null)
    {
        // Handle SCREAMING_SNAKE_CASE (e.g., FOOD_AND_DRINK_COFFEE)
        if (enumName.Contains('_'))
        {
            // Strip the category prefix if provided
            if (!string.IsNullOrEmpty(prefixToRemove) && enumName.StartsWith(prefixToRemove + "_"))
            {
                enumName = enumName.Substring(prefixToRemove.Length + 1);
            }

            var parts = enumName.Split('_');
            return string.Join(" ", parts.Select(p =>
                char.ToUpper(p[0]) + p.Substring(1).ToLower()));
        }

        // Handle PascalCase (e.g., FoodAndDrink)
        var camelCaseParts = System.Text.RegularExpressions.Regex.Matches(enumName, "[A-Z][a-z]*")
            .Cast<System.Text.RegularExpressions.Match>()
            .Select(m => m.Value)
            .ToList();
        return string.Join(" ", camelCaseParts);
    }

    private List<PlaidDetailedCategory> GetSubcategoriesForPrimary(string primaryCategoryString)
    {
        if (!Enum.TryParse<PlaidPrimaryCategory>(primaryCategoryString, out var primaryCategory))
        {
            return [];
        }

        var primaryPrefix = CategoryUtils.ToPlaidCode(primaryCategory);
        var allDetailed = Enum.GetValues<PlaidDetailedCategory>()
            .Where(c => c != PlaidDetailedCategory.Unknown)
            .ToList();

        return allDetailed
            .Where(dc => dc.ToString().StartsWith(primaryPrefix + "_", StringComparison.Ordinal))
            .OrderBy(dc => dc.ToString())
            .ToList();
    }
}

/// <summary>
/// Represents a group of transactions with the same description and merchant.
/// </summary>
public class TransactionGroup
{
    public string Description { get; set; } = "";
    public string? Merchant { get; set; }
    public int Count { get; set; }
    public decimal TotalAmount { get; set; }
    public List<Transaction> Transactions { get; set; } = [];
}


