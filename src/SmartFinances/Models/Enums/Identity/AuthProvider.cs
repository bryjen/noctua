namespace SmartFinances.Models.Enums.Identity;

/// <summary>
/// Authentication source for a user account.
/// </summary>
public enum AuthProvider
{
    /// <summary>
    /// In-house email/password authentication.
    /// </summary>
    Local,

    /// <summary>
    /// Google OAuth authentication.
    /// </summary>
    Google,

    /// <summary>
    /// Microsoft OAuth authentication.
    /// </summary>
    Microsoft
}
