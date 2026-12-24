using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Plaid;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.Transactions;
using SmartFinances.Services.User.Context;

namespace SmartFinances.Web.Services;

/// <summary>
/// Return type for table-specific data (bottom panel).
/// </summary>
public record TableData(
    List<Transaction> Transactions,
    List<DailyAggregate> DailyAggregates,
    Dictionary<string, string> AccountLookup
);

/// <summary>
/// Facade service that eliminates duplicate data fetching between TransactionsTopPanel and TransactionsBottomPanel.
/// Provides parallel fetching and userId caching for better performance.
/// </summary>
public class TransactionDataFacade
{
    private readonly IUserContext _userContext;
    private readonly TransactionService _transactionService;
    private readonly TransactionOrchestrator _orchestrator;
    private readonly PlaidAccountService _accountService;
    
    // Cached userId (safe because service is scoped per request/circuit)
    private Guid? _cachedUserId;
    
    public TransactionDataFacade(
        IUserContext userContext,
        TransactionService transactionService,
        TransactionOrchestrator orchestrator,
        PlaidAccountService accountService)
    {
        _userContext = userContext;
        _transactionService = transactionService;
        _orchestrator = orchestrator;
        _accountService = accountService;
    }
    
    /// <summary>
    /// Gets the current user ID, caching it to avoid repeated calls.
    /// </summary>
    public async Task<Guid> GetUserIdAsync()
    {
        _cachedUserId ??= await _userContext.GetCurrentUserIdAsync();
        return _cachedUserId.Value;
    }
    
    /// <summary>
    /// Fetches chart data (debit/credit series and daily aggregates) for the top panel.
    /// Returns empty data if accountId is null or empty.
    /// Fetches both datasets in parallel for better performance.
    /// </summary>
    public async Task<(List<DebitCreditDailyPoint> DebitCreditSeries, List<DailyAggregate> DailyAggregates)> 
        GetChartDataAsync(
            string? accountId, 
            CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
            return ([], []);
        
        var userId = await GetUserIdAsync();
        
        var debitCreditTask = _orchestrator.GetDebitCreditSeriesAsync(userId, accountId, ct: ct);  // for net in/out
        var dailyAggsTask = _orchestrator.GetDailyAggregatesAsync(userId, accountId, ct: ct);  // for net balance
        await Task.WhenAll(debitCreditTask, dailyAggsTask);
        
        return (debitCreditTask.Result, dailyAggsTask.Result);
    }
    
    /// <summary>
    /// Fetches table data (transactions, daily aggregates, and account lookup dictionary) for the bottom panel.
    /// Returns empty data if accountId is null or empty.
    /// Fetches all three datasets in parallel for better performance.
    /// </summary>
    public async Task<TableData> GetTableDataAsync(
        string? accountId, 
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
            return new TableData([], [], new Dictionary<string, string>());
        
        var userId = await GetUserIdAsync();
        
        // Fetch all three in parallel
        var transactionsTask = _transactionService.GetForAccountAsync(userId, accountId, ct);
        var dailyAggsTask = _orchestrator.GetDailyAggregatesAsync(userId, accountId, ct: ct);
        var accountsTask = _accountService.GetLinkedAccountsAsync(userId, ct);
        await Task.WhenAll(transactionsTask, dailyAggsTask, accountsTask);
        
        // Build account lookup dictionary (PlaidAccountId → "Name ••Mask")
        var accountLookup = accountsTask.Result.ToDictionary(
            a => a.PlaidAccountId,
            a => a.Mask is not null ? $"{a.Name} ••{a.Mask}" : a.Name
        );
        
        return new TableData(transactionsTask.Result, dailyAggsTask.Result, accountLookup);
    }
    
    /// <summary>
    /// Fetches spending and income totals for a given account and date range.
    /// Used by the top panel for hero stats.
    /// </summary>
    public async Task<(decimal Spending, decimal Income)> GetTotalsAsync(
        string? accountId,
        DateOnly rangeStart,
        DateOnly rangeEnd,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(accountId))
            return (0m, 0m);
        
        var userId = await GetUserIdAsync();
        var totals = await _transactionService.GetTotalsAsync(
            userId, accountId, rangeStart, rangeEnd, ct);
        
        return (totals.TotalSpending, totals.TotalIncome);
    }
}
