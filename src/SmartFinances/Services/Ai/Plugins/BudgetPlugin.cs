using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Services;

namespace SmartFinances.Services.Ai.Plugins;

public class BudgetPlugin(TrackedBudgetService trackedBudgetService, BudgetService budgetService, AiState aiState)
{
    [Description("Gets the user's tracked budgets for a given month, including how much they've spent, projected spend, and daily allowance per category.")]
    public async Task<List<TrackedBudgetService.TrackedBudgetViewModel>> GetTrackedBudgets(
        [Description("The month as a number (1-12).")] int month,
        [Description("The year as a 4-digit number.")] int year)
    {
        var categorySpend = await budgetService.GetCategorySpendAsync(aiState.UserId, month, year);
        return await trackedBudgetService.GetViewModelsAsync(aiState.UserId, month, year, categorySpend);
    }

    [Description("Creates or updates a budget limit for a specific category and month. If a budget already exists for that category/month/year it will be overwritten.")]
    public async Task<string> SetBudget(
        [Description("The category name (must match exactly, e.g. 'Food And Drink').")] string category,
        [Description("The spending limit amount.")] decimal limitAmount,
        [Description("The month as a number (1-12).")] int month,
        [Description("The year as a 4-digit number.")] int year)
    {
        await trackedBudgetService.AddAsync(aiState.UserId, category, month, year, limitAmount);
        return $"Budget set: {category} = {limitAmount:C} for {month}/{year}.";
    }

    [Description("Deletes a tracked budget for a specific category and month.")]
    public async Task<string> DeleteBudget(
        [Description("The category name (must match exactly, e.g. 'Food And Drink').")] string category,
        [Description("The month as a number (1-12).")] int month,
        [Description("The year as a 4-digit number.")] int year)
    {
        var budgets = await trackedBudgetService.GetAsync(aiState.UserId, month, year);
        var match = budgets.FirstOrDefault(b => string.Equals(b.Category, category, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            return $"No budget found for '{category}' in {month}/{year}.";
        await trackedBudgetService.DeleteAsync(match.Id);
        return $"Budget deleted: {category} for {month}/{year}.";
    }

    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(GetTrackedBudgets);
        yield return AIFunctionFactory.Create(SetBudget);
        yield return AIFunctionFactory.Create(DeleteBudget);
    }
}
