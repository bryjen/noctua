namespace SmartFinances.Web.Pages.Finances.Subscriptions.Models;

/// <summary>
/// The eligible streams plus how many outflows were left out because their frequency is unknown.
/// </summary>
public sealed record EligibleStreamSet(IReadOnlyList<EligibleStream> Streams, int ExcludedCount)
{
    public static EligibleStreamSet Empty { get; } = new([], 0);
}
