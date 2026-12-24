namespace SmartFinances.Services.Plaid.Infrastructure;

/// <summary>
/// Extension methods for PlaidEnvironment enum.
/// Provides safe parsing and conversion utilities.
/// </summary>
public static class PlaidEnvironmentExtensions
{
    /// <summary>
    /// Detects environment from a Plaid token (public, access, or refresh).
    /// Sandbox tokens start with "public-sandbox-" or contain "sandbox".
    /// </summary>
    /// <param name="token">Plaid public, access, or refresh token</param>
    /// <returns>PlaidEnvironment.Sandbox if token indicates sandbox, Production otherwise</returns>
    public static PlaidEnvironment DetectFromToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return PlaidEnvironment.Production;

        if (token.StartsWith("public-sandbox-", StringComparison.OrdinalIgnoreCase) ||
            token.Contains("sandbox", StringComparison.OrdinalIgnoreCase))
        {
            return PlaidEnvironment.Sandbox;
        }

        return PlaidEnvironment.Production;
    }

    /// <summary>
    /// Converts PlaidEnvironment enum to string for Plaid API calls and logging.
    /// </summary>
    /// <param name="env">PlaidEnvironment value</param>
    /// <returns>"sandbox" or "production"</returns>
    public static string ToPlaidString(this PlaidEnvironment env) =>
        env == PlaidEnvironment.Sandbox ? "sandbox" : "production";

    /// <summary>
    /// Parses a string to PlaidEnvironment enum with safe fallback.
    /// </summary>
    /// <param name="value">String representation ("sandbox" or "production")</param>
    /// <returns>PlaidEnvironment enum value, defaults to Production for unrecognized values</returns>
    public static PlaidEnvironment Parse(string? value) =>
        value?.ToLowerInvariant() switch
        {
            "sandbox" => PlaidEnvironment.Sandbox,
            "production" => PlaidEnvironment.Production,
            _ => PlaidEnvironment.Production // Safe default: production
        };

    /// <summary>
    /// Tries to parse a string to PlaidEnvironment enum.
    /// </summary>
    public static bool TryParse(string? value, out PlaidEnvironment result)
    {
        result = Parse(value);
        return value?.ToLowerInvariant() is "sandbox" or "production";
    }
}
