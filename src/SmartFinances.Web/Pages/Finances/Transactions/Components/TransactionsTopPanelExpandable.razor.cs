using Microsoft.AspNetCore.Components;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Transactions;
using SmartFinances.Web.Pages.Finances.Transactions.Models;
using SmartFinances.Web.Services;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components;

public partial class TransactionsTopPanelExpandable : ComponentBase, IAsyncDisposable
{
    [Inject] 
    private TransactionDataFacade DataFacade { get; set; } = null!;
    [Inject] 
    private ILogger<TransactionsTopPanelExpandable> Logger { get; set; } = null!;

    [Parameter] 
    public string? SelectedAccountId { get; set; }
    [Parameter] 
    public LinkedAccountView? SelectedAccount { get; set; }

    private bool _expanded;
    private bool _collapsedLoading = true;
    private decimal _totalIncome;
    private decimal _totalSpending;

    // Computed properties for collapsed view
    private decimal NetChange => _totalIncome - _totalSpending;
    private string NetChangeInteger => (NetChange < 0 ? "-" : "") + "$" + Math.Floor(Math.Abs(NetChange)).ToString("N0");
    private string NetChangeCents => "." + ((int)(Math.Abs(NetChange) * 100) % 100).ToString("D2");
    private string MonthLabel => DateTime.Today.ToString("MMMM").ToUpperInvariant();
    private string IncomeFormatted => _totalIncome.ToString("C");
    private string SpendingFormatted => _totalSpending.ToString("C");
    private string NetChangeColorClass => NetChange >= 0 ? "text-income" : "text-expense";

    // Expanded view state
    // NOTE: TotalSpending/TotalIncome in the expanded view respect the selected date range (_rangeStart, _rangeEnd),
    // whereas _totalIncome/_totalSpending are always month-to-date for the collapsed view.
    // These are intentionally different calculations for different UI scopes.
    private GraphView _graphView = GraphView.NetInOut;
    private DateOnly _rangeStart = DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    private DateOnly _rangeEnd = DateOnly.FromDateTime(DateTime.Today);
    protected string? ActivePreset { get; private set; } = "1M";
    private bool _rangePickerOpen;

    private CancellationTokenSource? _cts;
    private string? _errorMessage;

    private List<DebitCreditDailyPoint> _debitCreditSeries = [];
    protected IReadOnlyList<string> ChartLabels { get; private set; } = [];
    protected IReadOnlyList<double> ChartDebit { get; private set; } = [];
    protected IReadOnlyList<double> ChartCredit { get; private set; } = [];

    protected List<DailyAggregate> DailyAggregates { get; set; } = [];
    protected decimal TotalSpending { get; set; }
    protected decimal TotalIncome { get; set; }

    protected bool _expandedLoading { get; private set; } = true;
    private string? _lastSeenAccountId;
    private string? _lastLoadedAccountId;

    // Computed properties for date range
    protected DateOnly? RangeStart
    {
        get => _rangeStart;
        set
        {
            _rangeStart = value ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
            ActivePreset = null;
            _ = RefreshRangeTotalsAsync();
        }
    }

    protected DateOnly? RangeEnd
    {
        get => _rangeEnd;
        set
        {
            _rangeEnd = value ?? DateOnly.FromDateTime(DateTime.Today);
            ActivePreset = null;
            if (value is not null)
                _rangePickerOpen = false;
            _ = RefreshRangeTotalsAsync();
        }
    }

    private Task OnRangeStartChanged(DateOnly? value)
    {
        RangeStart = value;
        return Task.CompletedTask;
    }

    private Task OnRangeEndChanged(DateOnly? value)
    {
        RangeEnd = value;
        return Task.CompletedTask;
    }

    private string RangeStartText => _rangeStart.ToString("MMM dd, yyyy").ToUpperInvariant();
    private string RangeEndText => _rangeEnd.ToString("MMM dd, yyyy").ToUpperInvariant();

    private decimal NetSavings => TotalIncome - TotalSpending;
    private string NetSavingsInteger => (NetSavings < 0 ? "-" : "") + "$" + Math.Floor(Math.Abs(NetSavings)).ToString("N0");
    private string NetSavingsCents => "." + ((int)(Math.Abs(NetSavings) * 100) % 100).ToString("D2");
    private string PeriodLabel => $"Net change — {DateTime.Today:MMMM}";

    // Balance chart data
    private IReadOnlyList<DailyAggregate> BalanceAggregatesInRange =>
        DailyAggregates
            .Where(p => DateOnly.FromDateTime(p.Date) >= _rangeStart && DateOnly.FromDateTime(p.Date) <= _rangeEnd)
            .OrderBy(p => p.Date)
            .ToList();

    private IReadOnlyList<DailyPoint> BalanceChartData =>
        BalanceAggregatesInRange
            .Select(p => new DailyPoint(DateOnly.FromDateTime(p.Date), p.Date.ToString("MMM d"), (double)p.EndBalance))
            .ToList();

    private IReadOnlyList<string> BalanceChartLabels => BalanceChartData.Select(p => p.Label).ToList();
    private IReadOnlyList<double> BalanceChartValues => BalanceChartData.Select(p => p.Balance).ToList();

    private decimal? BalanceStart => BalanceAggregatesInRange.Count > 0 ? BalanceAggregatesInRange[0].EndBalance : null;
    private decimal? BalanceEnd => BalanceAggregatesInRange.Count > 0 ? BalanceAggregatesInRange[^1].EndBalance : null;
    private decimal? BalanceDelta => BalanceStart.HasValue && BalanceEnd.HasValue ? BalanceEnd - BalanceStart : null;

    private string BalancePeriodLabel =>
        _rangeStart == _rangeEnd
            ? $"Balance — {_rangeEnd:MMM d}"
            : $"Balance — {_rangeStart:MMM d}–{_rangeEnd:MMM d}";

    private string BalanceEndClass =>
        BalanceEnd.HasValue
            ? BalanceEnd > 0 ? "text-income" : BalanceEnd < 0 ? "text-expense" : "text-muted-foreground"
            : "text-muted-foreground";

    private string BalanceDeltaClass =>
        BalanceDelta.HasValue
            ? BalanceDelta > 0 ? "text-income" : BalanceDelta < 0 ? "text-expense" : "text-muted-foreground"
            : "text-muted-foreground";

    private string BalanceStartText => BalanceStart?.ToString("C") ?? "—";
    private string BalanceEndText => BalanceEnd?.ToString("C") ?? "—";

    private string BalanceDeltaText => BalanceDelta.HasValue
        ? (BalanceDelta.Value >= 0 ? "+" : "-") + Math.Abs(BalanceDelta.Value).ToString("C")
        : "—";

    private string BalanceEndInteger => BalanceEnd.HasValue
        ? (BalanceEnd.Value < 0 ? "-" : "") + "$" + Math.Floor(Math.Abs(BalanceEnd.Value)).ToString("N0")
        : "—";

    private string BalanceEndCents => BalanceEnd.HasValue
        ? "." + ((int)(Math.Abs(BalanceEnd.Value) * 100) % 100).ToString("D2")
        : "";

    protected override async Task OnInitializedAsync()
    {
        await LoadDataAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        // Only reload collapsed view if account actually changed
        if (_lastLoadedAccountId != SelectedAccountId && !string.IsNullOrWhiteSpace(SelectedAccountId))
        {
            _lastLoadedAccountId = SelectedAccountId;
            await LoadDataAsync();
        }

        // Handle expanded view refresh when account changes
        if (_lastSeenAccountId != SelectedAccountId)
        {
            _lastSeenAccountId = SelectedAccountId;
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            if (_expanded)
            {
                await RefreshAsync(_cts.Token);
            }
        }
    }

    /// <summary>
    /// Fetches pre-aggregated totals directly from database for performance.
    /// Note: The page component loads raw transactions for filtering/display,
    /// but computing aggregates client-side on large datasets would be expensive.
    /// This method fetches pre-computed aggregates from the database instead.
    /// </summary>
    private async Task LoadDataAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedAccountId))
        {
            _totalIncome = 0;
            _totalSpending = 0;
            _collapsedLoading = false;
            return;
        }

        _collapsedLoading = true;
        try
        {
            var today = DateTime.Today;
            var rangeStart = DateOnly.FromDateTime(new DateTime(today.Year, today.Month, 1));
            var rangeEnd = DateOnly.FromDateTime(today);

            var (spending, income) = await DataFacade.GetTotalsAsync(
                SelectedAccountId, rangeStart, rangeEnd);

            _totalSpending = spending;
            _totalIncome = income;
        }
        finally
        {
            _collapsedLoading = false;
        }
    }

    private async Task OnExpandAsync()
    {
        if (!_expandedLoading)
        {
            return; // Already loaded
        }

        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        await RefreshAsync(_cts.Token);
    }

    private async Task RefreshAsync(CancellationToken ct = default)
    {
        _expandedLoading = true;
        _errorMessage = null;
        StateHasChanged();

        try
        {
            await FetchChartDataAsync(ct);
            await FetchTotalsAsync(ct);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            _errorMessage = "Failed to load chart data. Please try again.";
            Logger.LogError(ex, "Failed to refresh chart for account {AccountId}", SelectedAccountId);
        }
        finally
        {
            _expandedLoading = false;
            StateHasChanged();
        }
    }

    private async Task FetchChartDataAsync(CancellationToken ct = default)
    {
        var data = await DataFacade.GetChartDataAsync(SelectedAccountId, ct);

        _debitCreditSeries = data.DebitCreditSeries;
        DailyAggregates = data.DailyAggregates;

        RebuildChartSeries();
    }

    private async Task FetchTotalsAsync(CancellationToken ct = default)
    {
        var (spending, income) = await DataFacade.GetTotalsAsync(
            SelectedAccountId, _rangeStart, _rangeEnd, ct);

        TotalSpending = spending;
        TotalIncome = income;
    }

    private async Task RefreshRangeTotalsAsync()
    {
        await FetchTotalsAsync();
        RebuildChartSeries();
        StateHasChanged();
    }

    private void RebuildChartSeries()
    {
        var filtered = _debitCreditSeries
            .Where(p => p.Date >= _rangeStart && p.Date <= _rangeEnd)
            .ToList();

        ChartLabels = filtered.Select(p => p.Label).ToList();

        var cumulDebit = new List<double>(filtered.Count);
        var cumulCredit = new List<double>(filtered.Count);
        double runDebit = 0, runCredit = 0;
        foreach (var p in filtered)
        {
            runDebit += p.Inflow;
            runCredit += p.Outflow;
            cumulDebit.Add(runDebit);
            cumulCredit.Add(runCredit);
        }
        ChartDebit = cumulDebit;
        ChartCredit = cumulCredit;
    }

    protected void ApplyPreset(string preset)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        _rangeStart = preset switch
        {
            "1W" => today.AddDays(-7),
            "1M" => today.AddMonths(-1),
            "3M" => today.AddMonths(-3),
            "6M" => today.AddMonths(-6),
            "YTD" => new DateOnly(today.Year, 1, 1),
            _ => today.AddMonths(-1),
        };
        _rangeEnd = today;
        ActivePreset = preset;
        _ = RefreshRangeTotalsAsync();
    }

    protected string PresetButtonClass(string preset)
    {
        var isActive = ActivePreset == preset;
        return isActive
            ? "px-3 py-1.5 text-[10px] font-bold tracking-widest text-foreground bg-muted/70 rounded-md border border-border/60 shadow-sm transition-all uppercase"
            : "px-3 py-1.5 text-[10px] font-bold tracking-widest text-muted-foreground/70 hover:text-foreground transition-colors uppercase";
    }

    protected string GraphViewButtonClass(GraphView view)
    {
        var isActive = _graphView == view;
        var baseClasses = "inline-flex items-center gap-1.5 px-3 py-1.5 text-[11px] font-semibold rounded-md border transition-colors";
        var activeClasses = "bg-muted/70 text-foreground border-border";
        var inactiveClasses = "text-muted-foreground/70 border-border/60 hover:text-foreground hover:bg-muted/40";
        return $"{baseClasses} {(isActive ? activeClasses : inactiveClasses)}";
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
