using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Attributes;

/// <summary>
/// Metadata for Plaid account subtypes.
/// Enables reflection-based parsing and display formatting.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class AccountTypeMetadataAttribute : Attribute
{
    /// <summary>
    /// Human-readable display name for the account subtype.
    /// </summary>
    public string DisplayName { get; }

    /// <summary>
    /// Parent account type for this subtype.
    /// </summary>
    public AccountType ParentType { get; }

    /// <summary>
    /// All Plaid API strings that parse to this subtype.
    /// Examples: "checking", "savings" => Depository subtypes
    /// Note: Some parse names are ambiguous and require parent AccountType for resolution.
    /// </summary>
    public string[] ParseNames { get; }

    public AccountTypeMetadataAttribute(string displayName, AccountType parentType, params string[] parseNames)
    {
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        ParentType = parentType;
        ParseNames = parseNames ?? Array.Empty<string>();
    }
}
