using System.Diagnostics.CodeAnalysis;

namespace SmartFinances.Web.Models.User;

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

/// <summary>
/// Application user record.
///
/// Current model is single-provider-per-account:
/// - <see cref="Provider"/> indicates the one active auth provider for this user.
/// - For <see cref="AuthProvider.Local"/>, <see cref="PasswordHash"/> must be populated and
///   <see cref="ProviderUserId"/> is typically null.
/// - For OAuth providers, <see cref="ProviderUserId"/> should be populated from the external provider,
///   and <see cref="PasswordHash"/> should be null.
/// </summary>
[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
[SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Global")]
public class User
{
    public Guid Id { get; set; }
    public required string Email { get; set; }

    /// <summary>
    /// BCrypt hash for Local accounts.
    /// Null for OAuth-based accounts.
    /// </summary>
    public string? PasswordHash { get; set; }

    /// <summary>
    /// The single authentication provider for this account.
    /// </summary>
    public required AuthProvider Provider { get; set; }

    /// <summary>
    /// External provider user identifier (for OAuth providers).
    /// Typically null for Local accounts.
    /// </summary>
    public string? ProviderUserId { get; set; }

    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Username { get; set; }
    public string? PhoneCountryCode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Country { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? PostalCode { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Onboarding state
    public bool HasLinkedAccount { get; set; }
    public bool HasSyncedTransactions { get; set; }
    public DateTime? OnboardingCompletedAt { get; set; }

    // Navigation properties
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public ICollection<PasswordResetRequest> PasswordResetRequests { get; set; } = new List<PasswordResetRequest>();
}
