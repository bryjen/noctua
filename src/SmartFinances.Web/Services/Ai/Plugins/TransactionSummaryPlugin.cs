using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Web.Services.Transactions;

namespace SmartFinances.Web.Services.Ai.Plugins;

public class TransactionSummaryPlugin(TransactionService transactionService, AiState aiState)
{
    [Description("Calculates the total spending and total income for a specific date range (e.g., this month, last week). Can optionally be filtered by a specific account ID.")]
    public async Task<string> GetSpendingAndIncomeTotalsAsync(
        [Description("The start date for the summary in YYYY-MM-DD format (optional).")] string? fromDateStr = null,
        [Description("The end date for the summary in YYYY-MM-DD format (optional).")] string? toDateStr = null,
        [Description("The specific account ID to filter by (optional).")] string? accountId = null)
    {
        DateOnly? from = null;
        if (!string.IsNullOrWhiteSpace(fromDateStr) && DateOnly.TryParse(fromDateStr, out var parsedFrom))
            from = parsedFrom;

        DateOnly? to = null;
        if (!string.IsNullOrWhiteSpace(toDateStr) && DateOnly.TryParse(toDateStr, out var parsedTo))
            to = parsedTo;

        var (spending, income) = await transactionService.GetTotalsAsync(aiState.UserId, accountId, from, to);

        return $"Total Spending: {spending:C}, Total Income: {income:C}";
    }

    /// <summary>
    /// Returns the functions provided by this plugin.
    /// </summary>
    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(GetSpendingAndIncomeTotalsAsync);
    }
}
