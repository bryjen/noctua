using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using SmartFinances.Attributes;
using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Services.Plaid.Parsing;

/// <summary>
/// Reflection-based cache for account type parsing and display formatting.
/// Replaces manual switch statements in AccountTypeParser.
/// Handles ambiguous parse names via AccountType context.
/// </summary>
public static class AccountTypeCache
{
    private static readonly Lazy<Dictionary<string, AccountSubtype>> GlobalParseLookup =
        new(BuildGlobalParseLookup);

    private static readonly Lazy<Dictionary<(AccountType, string), AccountSubtype>> ContextualParseLookup =
        new(BuildContextualParseLookup);

    private static readonly Lazy<Dictionary<AccountSubtype, string>> DisplayLookup =
        new(BuildDisplayLookup);

    private static readonly Lazy<Dictionary<AccountSubtype, AccountType>> ParentTypeLookup =
        new(BuildParentTypeLookup);

    /// <summary>
    /// Try parse account subtype from Plaid API string.
    /// Handles ambiguous cases (e.g., "hsa" could be Depository or Investment).
    /// If accountType is Unknown, uses contextual fallback from metadata.
    /// </summary>
    public static bool TryParseAccountSubtype(
        AccountType accountType,
        string? value,
        out AccountSubtype result)
    {
        result = AccountSubtype.Unknown;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = value.Trim().ToLowerInvariant();

        // First, try contextual lookup (resolves ambiguous names like "hsa", "paypal", "other")
        if (accountType != AccountType.Unknown &&
            ContextualParseLookup.Value.TryGetValue((accountType, normalized), out var contextualResult))
        {
            result = contextualResult;
            return true;
        }

        // Fall back to global lookup (unambiguous names)
        if (GlobalParseLookup.Value.TryGetValue(normalized, out var globalResult))
        {
            result = globalResult;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Try parse account subtype from Plaid API string (without parent type context).
    /// Falls back to default parent types from metadata.
    /// </summary>
    public static bool TryParseAccountSubtype(string? value, out AccountSubtype result)
    {
        result = AccountSubtype.Unknown;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var normalized = value.Trim().ToLowerInvariant();
        return GlobalParseLookup.Value.TryGetValue(normalized, out result) && result != AccountSubtype.Unknown;
    }

    /// <summary>
    /// Get human-readable display name for account subtype.
    /// </summary>
    public static string GetDisplayName(AccountSubtype subtype)
    {
        return DisplayLookup.Value.TryGetValue(subtype, out var name) ? name : "Unknown";
    }

    /// <summary>
    /// Get parent account type for a subtype.
    /// </summary>
    public static AccountType GetParentType(AccountSubtype subtype)
    {
        return ParentTypeLookup.Value.TryGetValue(subtype, out var parentType)
            ? parentType
            : AccountType.Unknown;
    }

    // --- Lazy initialization builders ---

    private static Dictionary<string, AccountSubtype> BuildGlobalParseLookup()
    {
        var lookup = new Dictionary<string, AccountSubtype>(StringComparer.OrdinalIgnoreCase);
        var fields = typeof(AccountSubtype).GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var field in fields)
        {
            var attr = field.GetCustomAttribute<AccountTypeMetadataAttribute>();
            if (attr == null)
                continue;

            var enumValue = (AccountSubtype)field.GetValue(null)!;

            // Add all parse names from metadata
            foreach (var parseName in attr.ParseNames)
            {
                // Skip ambiguous names; they need context
                if (IsAmbiguousName(parseName))
                    continue;

                lookup[parseName] = enumValue;
            }
        }

        return lookup;
    }

    private static Dictionary<(AccountType, string), AccountSubtype> BuildContextualParseLookup()
    {
        var lookup = new Dictionary<(AccountType, string), AccountSubtype>();
        var fields = typeof(AccountSubtype).GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var field in fields)
        {
            var attr = field.GetCustomAttribute<AccountTypeMetadataAttribute>();
            if (attr == null)
                continue;

            var enumValue = (AccountSubtype)field.GetValue(null)!;

            // For ambiguous names, register both with their parent context
            foreach (var parseName in attr.ParseNames)
            {
                if (IsAmbiguousName(parseName))
                {
                    lookup[(attr.ParentType, parseName)] = enumValue;
                }
            }
        }

        return lookup;
    }

    private static Dictionary<AccountSubtype, string> BuildDisplayLookup()
    {
        var lookup = new Dictionary<AccountSubtype, string>();
        var fields = typeof(AccountSubtype).GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var field in fields)
        {
            var attr = field.GetCustomAttribute<AccountTypeMetadataAttribute>();
            if (attr == null)
                continue;

            var enumValue = (AccountSubtype)field.GetValue(null)!;
            lookup[enumValue] = attr.DisplayName;
        }

        return lookup;
    }

    private static Dictionary<AccountSubtype, AccountType> BuildParentTypeLookup()
    {
        var lookup = new Dictionary<AccountSubtype, AccountType>();
        var fields = typeof(AccountSubtype).GetFields(BindingFlags.Public | BindingFlags.Static);

        foreach (var field in fields)
        {
            var attr = field.GetCustomAttribute<AccountTypeMetadataAttribute>();
            if (attr == null)
                continue;

            var enumValue = (AccountSubtype)field.GetValue(null)!;
            lookup[enumValue] = attr.ParentType;
        }

        return lookup;
    }

    /// <summary>
    /// Determine if a parse name is ambiguous (requires parent AccountType to resolve).
    /// Examples: "hsa", "paypal", "other" can belong to multiple account types.
    /// </summary>
    private static bool IsAmbiguousName(string parseName)
    {
        return parseName is "hsa" or "paypal" or "other";
    }
}
