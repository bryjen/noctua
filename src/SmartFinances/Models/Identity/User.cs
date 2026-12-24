using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Identity;
using SmartFinances.Models.Enums.Identity;

namespace SmartFinances.Models.Identity;

/// <summary>
/// Application user record.
///
/// Current model is single-provider-per-account:
/// - <see cref="Provider"/> indicates the one active auth provider for this user.
/// - For <see cref="AuthProvider.Local"/>, the base PasswordHash property must be populated.
/// - For OAuth providers, <see cref="ProviderUserId"/> should be populated from the external provider,
///   and the base PasswordHash should be null.
/// </summary>
[SuppressMessage("ReSharper", "PropertyCanBeMadeInitOnly.Global")]
[SuppressMessage("ReSharper", "AutoPropertyCanBeMadeGetOnly.Global")]
public class User : IdentityUser<Guid>
{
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
    public string? AvatarUrl { get; set; }
    public string? PhoneCountryCode { get; set; }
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
}
