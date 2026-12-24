namespace SmartFinances.Models.Enums.Transactions;

/// <summary>
/// Indicates the origin and modification state of a recurring transaction.
/// </summary>
public enum RecurringSource
{
    /// Plaid created this, user hasn't touched it.
    PlaidDetected,

    /// Plaid created it, user customized Name/Category/etc.
    PlaidUserEdited,
    
    /// User created manually, never sync from Plaid.
    UserCreated
}

public static class RecurringSourceHelpers
{
    private static Dictionary<RecurringSource, string> _mapping = new()
    {
        [RecurringSource.PlaidDetected] = "Plaid",
        [RecurringSource.PlaidUserEdited] = "Plaid (User Edited)",
        [RecurringSource.UserCreated] = "User Created",
    };

    public static string ToEnumString(this RecurringSource recurringSource) =>
        recurringSource switch
        {
            RecurringSource.PlaidDetected or RecurringSource.PlaidUserEdited or RecurringSource.UserCreated => _mapping[recurringSource],
            _ => string.Empty
        };
}