using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Transactions;

namespace SmartFinances.Services.Ai.Plugins;

public class RecentTransactionsPlugin(TransactionService transactionService, AiState aiState)
{
    [Description("Searches the user's recent transactions. Can be used to find specific purchases by merchant, category, or just retrieve the most recent transactions.")]
    public async Task<List<Transaction>> SearchTransactionsAsync(
        [Description("The keyword to search for in merchant, category, or description (optional).")] string? searchQuery = null,
        [Description("The number of transactions to return (default is 10).")] int count = 10,
        [Description("The specific account ID to filter by (optional).")] string? accountId = null)
    {
        return await transactionService.GetPageAsync(aiState.UserId, skip: 0, take: count, searchQuery: searchQuery, accountId: accountId);
    }

    /// <summary>
    /// Returns the functions provided by this plugin.
    /// </summary>
    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(SearchTransactionsAsync);
    }
}
