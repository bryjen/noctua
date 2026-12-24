namespace SmartFinances.Web.Pages.Finances.Transactions.Models;

/// <summary>
/// Represents account selection scope for filtering transactions.
/// </summary>
public enum AccountScopeKind
{
    Account,      // Single account
    All,          // All accounts
    AllOutflow,   // All outflow transactions
    AllInflow     // All inflow transactions
}

/// <summary>
/// Account scope with optional account ID.
/// </summary>
public sealed record AccountScope(
    AccountScopeKind Kind,
    string? AccountId = null);

/// <summary>
/// Graph view mode for top panel.
/// </summary>
public enum GraphView
{
    NetInOut,        // Cumulative in/out flow
    RawBalance,      // Balance over time
}
