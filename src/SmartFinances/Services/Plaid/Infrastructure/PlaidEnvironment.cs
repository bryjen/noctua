namespace SmartFinances.Services.Plaid.Infrastructure;

/// <summary>
/// Represents the Plaid API environment.
/// Sandbox: For testing and development
/// Production: For live, real-world data
/// </summary>
public enum PlaidEnvironment
{
    Sandbox = 0,
    Production = 1
}
