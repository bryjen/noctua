namespace SmartFinances.Web.Services.Transactions;

public sealed record DailyPoint(DateOnly Date, string Label, double Balance);
public sealed record DailyAggregate(DateTime Date, decimal NetAmount, decimal EndBalance, int TxCount);

public sealed class TransactionOrchestrator(TransactionService transactionService)
{
    /// <summary>
    /// Returns one point per calendar day: the end-of-day balance for the given account.
    /// </summary>
    public async Task<List<DailyPoint>> GetDailySeriesAsync(string accountId)
    {
        var txs = await transactionService.GetForAccountAsync(accountId);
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
    /// Returns one aggregate row per calendar day for the given account.
    /// </summary>
    public async Task<List<DailyAggregate>> GetDailyAggregatesAsync(string accountId)
    {
        var txs = await transactionService.GetForAccountAsync(accountId);
        return txs
            .GroupBy(t => t.Date.Date)
            .OrderByDescending(g => g.Key)
            .Select(g =>
            {
                var credits = g.Where(t => t.Type.Equals("Credit", StringComparison.OrdinalIgnoreCase)).Sum(t => t.Amount);
                var debits  = g.Where(t => !t.Type.Equals("Credit", StringComparison.OrdinalIgnoreCase)).Sum(t => t.Amount);
                var net     = credits - debits;
                return new DailyAggregate(g.Key, net, g.Last().Balance, g.Count());
            })
            .ToList();
    }
}
