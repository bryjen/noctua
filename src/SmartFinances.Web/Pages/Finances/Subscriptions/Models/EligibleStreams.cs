using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Web.Pages.Finances.Subscriptions.Models;

/// <summary>
/// Single home for the subscription-analytics eligibility rules and the monthly normalization.
/// </summary>
public static class EligibleStreams
{
    /// <summary>
    /// Converts an amount that occurs at the given frequency into its monthly equivalent.
    /// Unknown has no defined cadence and returns null (callers exclude it).
    /// </summary>
    public static decimal? ToMonthly(RecurringFrequency frequency, decimal amount) => frequency switch
    {
        RecurringFrequency.Weekly => amount * 52m / 12m,
        RecurringFrequency.Biweekly => amount * 26m / 12m,
        RecurringFrequency.SemiMonthly => amount * 2m,
        RecurringFrequency.Monthly => amount,
        RecurringFrequency.Annually => amount / 12m,
        _ => null
    };

    /// <summary>
    /// Outflows only (AverageAmount &gt; 0), not Tombstoned. Streams with Unknown frequency are not included
    /// but are counted in <see cref="EligibleStreamSet.ExcludedCount"/> so totals are never silently wrong.
    /// Known limitation: assumes a single currency.
    /// </summary>
    public static EligibleStreamSet From(IEnumerable<RecurringTransaction>? transactions)
    {
        if (transactions is null)
        {
            return EligibleStreamSet.Empty;
        }

        var streams = new List<EligibleStream>();
        var excluded = 0;

        foreach (var t in transactions)
        {
            if (t.AverageAmount <= 0m || t.Status == RecurringStreamStatus.Tombstoned)
            {
                continue;
            }

            var monthly = ToMonthly(t.Frequency, t.AverageAmount);
            if (monthly is null)
            {
                excluded++;
                continue;
            }

            var name = string.IsNullOrWhiteSpace(t.MerchantName) ? t.Description : t.MerchantName!;
            streams.Add(new EligibleStream(
                t.Id,
                name,
                t.Frequency,
                t.Category.Primary.ToString(),
                t.AverageAmount,
                monthly.Value,
                t.PredictedNextDate));
        }

        return new EligibleStreamSet(streams, excluded);
    }
}
