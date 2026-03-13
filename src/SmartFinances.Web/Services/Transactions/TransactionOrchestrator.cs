namespace SmartFinances.Web.Services.Transactions;

public sealed record DailyPoint(DateOnly Date, string Label, double Balance);
public sealed record DailyAggregate(DateTime Date, decimal NetAmount, decimal EndBalance, int TxCount);
public sealed record DebitCreditDailyPoint(DateOnly Date, string Label, double Outflow, double Inflow);

public sealed class TransactionOrchestrator(TransactionService transactionService)
{
    /// <summary>
    /// Returns one point per calendar day: the end-of-day balance for the given account.
    /// </summary>
    public async Task<List<DailyPoint>> GetDailySeriesAsync(Guid userId, string accountId, CancellationToken ct = default)
    {
        var txs = await transactionService.GetForAccountAsync(userId, accountId, ct);
        return txs
            .GroupBy(t => t.Date.Date)
            .OrderBy(g => g.Key)
            .Select(g => new DailyPoint(
                DateOnly.FromDateTime(g.Key),
                g.Key.ToString("MMM d"),
                (double)g.Last().Balance))
            .ToList();
    }

    /// <summary>
    /// Returns one point per calendar day with the daily outflow and inflow totals for the given account.
    /// </summary>
    public async Task<List<DebitCreditDailyPoint>> GetDebitCreditSeriesAsync(Guid userId, string accountId, CancellationToken ct = default)
    {
        var txs = await transactionService.GetForAccountAsync(userId, accountId, ct);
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
    /// Returns one aggregate row per calendar day for the given account.
    /// </summary>
    public async Task<List<DailyAggregate>> GetDailyAggregatesAsync(Guid userId, string accountId, CancellationToken ct = default)
    {
        var txs = await transactionService.GetForAccountAsync(userId, accountId, ct);
        return txs
            .GroupBy(t => t.Date.Date)
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var inflows = g.Where(t => t.Amount < 0).Sum(t => -t.Amount);
                var outflows = g.Where(t => t.Amount > 0).Sum(t => t.Amount);
                var net     = inflows - outflows;
                return new DailyAggregate(g.Key, net, g.Last().Balance, g.Count());
            })
            .ToList();
    }
}
