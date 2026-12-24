using Going.Plaid.Entity;
using SmartFinances.Services.Plaid.Account;
using SmartFinances.Services.User;
using Transaction = SmartFinances.Models.Transactions.Transaction;

namespace SmartFinances.Services.Transactions;

public sealed record DailyPoint(DateOnly Date, string Label, double Balance);
public sealed record DailyAggregate(DateTime Date, decimal NetAmount, decimal EndBalance, int TxCount);
public sealed record DebitCreditDailyPoint(DateOnly Date, string Label, double Outflow, double Inflow);

public sealed class TransactionOrchestrator(
    TransactionService transactionService,
    PlaidAccountService plaidAccountService)
{
    /// <summary>
    /// Returns one point per calendar day with the daily outflow and inflow totals.
    /// Pass null accountId for all accounts, or a type filter ("Inflow"/"Outflow") to restrict scope.
    /// </summary>
    public async Task<List<DebitCreditDailyPoint>> GetDebitCreditSeriesAsync(
        Guid userId, 
        string? accountId, 
        string? typeFilter = null, 
        CancellationToken ct = default)
    {
        var txs = await FetchTransactionsAsync(userId, accountId, typeFilter, ct);
        return txs
            .GroupBy(t => t.Date.Date)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var outflow = (double)g.Where(t => t.Amount > 0).Sum(t => t.Amount);
                var inflow = (double)g.Where(t => t.Amount < 0).Sum(t => -t.Amount);
                return new DebitCreditDailyPoint(
                    DateOnly.FromDateTime(g.Key),
                    g.Key.ToString("MMM d"),
                    outflow,
                    inflow);
            })
            .ToList();
    }

    /// <summary>
    /// Returns one aggregate row per calendar day.
    /// Pass null accountId for all accounts, or a type filter ("Inflow"/"Outflow") to restrict scope.
    /// </summary>
    public async Task<List<DailyAggregate>> GetDailyAggregatesAsync(
        Guid userId, 
        string? accountId, 
        string? typeFilter = null, 
        CancellationToken ct = default)
    {
        var txsTask = FetchTransactionsAsync(userId, accountId, typeFilter, ct);
        var accountsTask = plaidAccountService.GetLinkedAccountsAsync(userId, ct);
        await Task.WhenAll(txsTask, accountsTask);
        var txs = txsTask.Result;
        var accounts = accountsTask.Result;
        
        // all accounts on null `accountId`
        if (accountId is not null)
            accounts = accounts.Where(account => account.PlaidAccountId == accountId).ToList();

        // TODO: Be able to assert that transactions are already distinct before it gets to this point
        var txByDate = txs
            .DistinctBy(t => t.PlaidTransactionId)
            .GroupBy(t => t.Date.Date)
            .OrderByDescending(g => g.Key)
            .ToList();
        var totalsPerDay = txByDate
            .Select(g => (g.Key, NumTx: g.ToList().Count, Total: g.Sum(t => -t.Amount)))
            .ToList();
        
        var totalCurrBalance = accounts.Sum(acc => acc.CurrentBalance ?? (decimal)0.0);
        var dailyAggregates = new List<DailyAggregate>();
        foreach (var (date, txCount, dayTotal) in totalsPerDay)
        {
            dailyAggregates.Add(new DailyAggregate(date, dayTotal, totalCurrBalance, txCount));
            totalCurrBalance -= dayTotal;
        }

        return dailyAggregates;
    }

    // Fetches transactions for a single account or all accounts, with an optional inflow/outflow filter.
    private async Task<List<Transaction>> FetchTransactionsAsync(
        Guid userId, 
        string? accountId, 
        string? typeFilter, 
        CancellationToken ct)
    {
        var txs = accountId is not null
            ? await transactionService.GetForAccountAsync(userId, accountId, ct)
            : await transactionService.GetAllOrderedAsync(userId, ct);

        return typeFilter switch
        {
            "Inflow"  => txs.Where(t => t.Amount < 0).OrderBy(t => t.Date).ThenBy(t => t.Id).ToList(),
            "Outflow" => txs.Where(t => t.Amount > 0).OrderBy(t => t.Date).ThenBy(t => t.Id).ToList(),
            _         => accountId is not null ? txs : txs.OrderBy(t => t.Date).ThenBy(t => t.Id).ToList()
        };
    }
}
