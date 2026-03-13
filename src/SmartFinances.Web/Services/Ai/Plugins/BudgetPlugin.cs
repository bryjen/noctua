using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Web.Services;

namespace SmartFinances.Web.Services.Ai.Plugins;

public class BudgetPlugin(BudgetService budgetService, AiState aiState)
{
    [Description("Gets a breakdown of how much the user spent in various top-level categories (e.g., Food, Transport, Utilities) for a specific month and year.")]
    public async Task<List<BudgetService.CategorySpend>> GetCategorySpendingAsync(
        [Description("The month as a number (1-12).")] int month,
        [Description("The year as a 4-digit number.")] int year,
        [Description("The specific account ID to filter by (optional).")] string? accountId = null)
    {
        return await budgetService.GetCategorySpendAsync(aiState.UserId, month, year, accountId);
    }

    /// <summary>
    /// Returns the functions provided by this plugin.
    /// </summary>
    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(GetCategorySpendingAsync);
    }
}
