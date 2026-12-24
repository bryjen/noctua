using Microsoft.AspNetCore.Components;
using SmartFinances.Web.Pages.Finances.Subscriptions.Models;

namespace SmartFinances.Web.Pages.Finances.Subscriptions.Components;

/// <summary>
/// Programmatic subscription analytics (monthly/annual cost, category breakdown, top subscriptions, next charge).
/// Receives already-eligible streams and does its own aggregation; no queries, no AI.
/// </summary>
public partial class AnalyticsSummary : ComponentBase
{
    [Parameter]
    public IReadOnlyList<EligibleStream> Streams { get; set; } = [];

    [Parameter]
    public int ExcludedCount { get; set; }

    public sealed record CategorySlice(string Name, decimal Monthly, decimal Percent);

    public sealed record TopItem(string Name, string Frequency, decimal Monthly, decimal Percent);

    public sealed record NextChargeInfo(string Name, decimal Amount, DateOnly Date);

    public sealed record SummaryData(
        decimal MonthlyTotal,
        decimal AnnualTotal,
        int ActiveCount,
        NextChargeInfo? NextCharge,
        IReadOnlyList<CategorySlice> ByCategory,
        IReadOnlyList<TopItem> Top)
    {
        public static SummaryData Empty { get; } = new(0m, 0m, 0, null, [], []);
    }

    private SummaryData _data = SummaryData.Empty;

    protected override void OnParametersSet()
    {
        _data = Compute(Streams, DateOnly.FromDateTime(DateTime.Today));
    }

    /// <summary>Aggregates the streams. Percentages are of the monthly total; 0 when the total is 0.</summary>
    public static SummaryData Compute(IReadOnlyList<EligibleStream>? streams, DateOnly today)
    {
        if (streams is null || streams.Count == 0)
        {
            return SummaryData.Empty;
        }

        var monthlyTotal = streams.Sum(s => s.Monthly);

        decimal Pct(decimal value) => monthlyTotal > 0m ? value / monthlyTotal * 100m : 0m;

        var byCategory = streams
            .GroupBy(s => s.Category)
            .Select(g => new CategorySlice(g.Key, g.Sum(s => s.Monthly), Pct(g.Sum(s => s.Monthly))))
            .OrderByDescending(c => c.Monthly)
            .ToList();

        var top = streams
            .OrderByDescending(s => s.Monthly)
            .Take(5)
            .Select(s => new TopItem(s.Name, s.Frequency.ToString(), s.Monthly, Pct(s.Monthly)))
            .ToList();

        var next = streams
            .Where(s => s.NextDate.HasValue && s.NextDate.Value >= today)
            .OrderBy(s => s.NextDate)
            .Select(s => new NextChargeInfo(s.Name, s.Amount, s.NextDate!.Value))
            .FirstOrDefault();

        return new SummaryData(monthlyTotal, monthlyTotal * 12m, streams.Count, next, byCategory, top);
    }
}
