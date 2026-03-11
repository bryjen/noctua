using System.ComponentModel;
using Microsoft.Extensions.AI;
using SmartFinances.Web.Models.Plaid;
using SmartFinances.Web.Services.Plaid;

namespace SmartFinances.Web.Services.Ai.Plugins;

public class AccountPlugin(PlaidAccountService accountService, AiState aiState)
{
    [Description("Retrieves a list of the user's linked financial accounts, including their current and available balances, account types, and institution names.")]
    public async Task<List<LinkedAccountView>> GetLinkedAccountsAsync()
    {
        return await accountService.GetLinkedAccountsAsync(aiState.UserId);
    }

    /// <summary>
    /// Returns the functions provided by this plugin.
    /// </summary>
    public IEnumerable<AITool> AsAiTools()
    {
        yield return AIFunctionFactory.Create(GetLinkedAccountsAsync);
    }
}
