using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Transactions;
using SmartFinances.Web.Pages.Finances.Subscriptions.Models;

namespace SmartFinances.Web.Pages.Finances.Subscriptions.Components;

/// <summary>
/// Thin container for the Analytics tab. Derives the eligible streams once from the loaded recurring
/// transactions and hands them to the programmatic and AI components. Holds no calculation or markup of its own.
/// </summary>
public partial class Analytics : ComponentBase
{
    [Parameter]
    public IReadOnlyList<RecurringTransaction> Transactions { get; set; } = [];

    private EligibleStreamSet _set = EligibleStreamSet.Empty;

    protected override void OnParametersSet()
    {
        _set = EligibleStreams.From(Transactions);
    }
}
