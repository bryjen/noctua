using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Plaid.Sync;
using SmartFinances.Services.User.Context;

namespace SmartFinances.Web.Pages.Debug.Plaid;

public partial class SubscriptionsDebug : ComponentBase
{
    [Inject] private PlaidRecurringSyncService PlaidRecurringSyncService { get; set; } = null!;
    [Inject] private IUserContext UserContext { get; set; } = null!;

    private bool _isLoading = true;
    private bool _isRefreshing;
    private string? _errorMessage;
    private List<RecurringItemSnapshot> _items = [];
    private List<RecurringTransaction> _transactions = [];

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
            var cache = await PlaidRecurringSyncService.GetLatestForUserAsync(userId);
            _items = cache.Items.ToList();
            _transactions = cache.Streams.ToList();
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
        _isRefreshing = true;
        _errorMessage = null;
        try
        {
            var userId = await UserContext.GetCurrentUserIdAsync();
            var cache = await PlaidRecurringSyncService.RefreshAsync(userId);
            _items = cache.Items.ToList();
            _transactions = cache.Streams.ToList();
        }
        catch (Exception ex)
        {
            _errorMessage = ex.Message;
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private string LastRefreshedText =>
        _items.Count == 0 ? "Never" : _items.Max(i => i.FetchedAt).ToLocalTime().ToString("MMM d, yyyy h:mm tt");

    private int ItemCount => _items.Count;
    private int TotalStreamCount => _transactions.Count;
    private int ActiveStreamCount => _transactions.Count(t => t.IsActive);
    private decimal AverageTotal => _transactions.Sum(t => t.AverageAmount);

    private string NextPaymentText
    {
        get
        {
            var next = _transactions
                .Where(t => t.PredictedNextDate.HasValue)
                .Select(t => t.PredictedNextDate!.Value)
                .OrderBy(d => d)
                .FirstOrDefault();
            return next == default ? "—" : next.ToString("MMM d, yyyy");
        }
    }

    private IReadOnlyList<RecurringTransaction> AllTransactions =>
        _transactions.OrderBy(t => t.PredictedNextDate).ToList();
}
