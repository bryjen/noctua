using Going.Plaid;
using Microsoft.Extensions.DependencyInjection;

namespace SmartFinances.Services.Plaid.Infrastructure;

/// <summary>
/// Resolves the appropriate PlaidClient based on the environment (Sandbox vs Production).
/// Uses Keyed Services for singleton instance management.
/// </summary>
public sealed class PlaidClientFactory(IServiceProvider serviceProvider)
{
    /// <summary>
    /// Gets the PlaidClient for the specified environment.
    /// </summary>
    /// <param name="environment">PlaidEnvironment enum value</param>
    /// <returns>Configured PlaidClient for the environment</returns>
    public PlaidClient GetClient(PlaidEnvironment environment)
    {
        var key = environment.ToPlaidString();
        return serviceProvider.GetRequiredKeyedService<PlaidClient>(key);
    }
}
