using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.User.Context;
using SmartFinances.Web.Components.ErrorHandling;

namespace SmartFinances.Web.Pages.Finances.Subscriptions;

public partial class Index : ComponentBase
{
    [Inject]
    public required PlaidRecurringSyncService PlaidRecurringSyncService { get; set; }
    [Inject]
    public required RecurringTransactionService RecurringTransactionService { get; set; }
    [Inject]
    public required IUserContext UserContext { get; set; }
    [Inject]
    public required NoctuaSonnerService Sonner { get; set; }
    [Inject]
    public required NavigationManager NavigationManager { get; set; }

    private bool _isLoading = true;
    private string? _errorMessage;
    private List<RecurringTransaction> _transactions = [];

    public enum RecurringView { Inflow, Outflow, Analytics}
    private RecurringView _recurringView = RecurringView.Outflow;

    protected string GraphViewButtonClass(RecurringView view)
    {
        var isActive = _recurringView == view;
        var baseClasses = "inline-flex h-full items-center gap-1.5 px-3 py-1.5 text-[11px] font-semibold rounded-md border transition-colors";
        var activeClasses = "bg-muted/70 text-foreground border-border";
        var inactiveClasses = "text-muted-foreground/70 border-border/60 hover:text-primary hover:bg-muted/40 cursor-pointer";
        return $"{baseClasses} {(isActive ? activeClasses : inactiveClasses)}";
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        _errorMessage = null;
        try
        {
            var userId = await UserContext.GetCurrentUserIdAsync();
            _transactions = await RecurringTransactionService.GetActiveForUserAsync(userId);
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task RefreshAsync()
    {
        _isLoading = true;
        _errorMessage = null;
        try
        {
            var refreshTask = Task.Run(async () =>
            {
                var userId = await UserContext.GetCurrentUserIdAsync();
                // syncs with plaid state, follow-up call below (thru "non-plaid" service) actually queries the data
                // refresh is side-effect-ful, we'd prefer just one source of truth though
                _ = await PlaidRecurringSyncService.RefreshAsync(userId); 
                
                _transactions = await RecurringTransactionService.GetActiveForUserAsync(userId);
            });
            await Sonner.InHousePromiseAsync(
                refreshTask, 
                "Refreshing subscriptions...", 
                "Subscriptions successfully refreshed");
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task DebugDeleteAllAsync()
    {
        try
        {
            var userId = await UserContext.GetCurrentUserIdAsync();
            var count = await RecurringTransactionService.DeleteAllForUserAsync(userId);
            _errorMessage = $"Deleted {count} recurring transactions";
            _transactions.Clear();
        }
        catch (Exception ex)
        {
            _errorMessage = $"Error deleting: {ex.Message}";
        }
    }

    private IReadOnlyList<RecurringTransaction> InflowTransactions =>
        _transactions.Where(t => t.AverageAmount < 0m)
            .OrderByDescending(rt => rt.Starred)
            .ThenBy(rt => rt.PredictedNextDate)
            .ToList();

    private IReadOnlyList<RecurringTransaction> OutflowTransactions =>
        _transactions
            .Where(rt => rt.AverageAmount > 0m)
            .OrderByDescending(rt => rt.Starred)
            .ThenBy(rt => rt.PredictedNextDate)
            .ToList();

    private IEnumerable<RecurringTransaction> GetFilteredTransactions() =>
        _recurringView switch
        {
            RecurringView.Inflow => InflowTransactions,
            RecurringView.Outflow => OutflowTransactions,
            _ => []
        };
}
