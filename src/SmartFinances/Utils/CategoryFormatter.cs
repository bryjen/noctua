namespace SmartFinances.Utils;

/// <summary>
/// Utility for formatting category enum names and values for display.
/// </summary>
public static class CategoryFormatter
{
    /// <summary>
    /// Convert PascalCase enum names to Title Case (e.g., "GovernmentAndNonProfit" → "Government And Non Profit").
    /// </summary>
    public static string FormatPrimaryCategory(string enumName)
    {
        var parts = System.Text.RegularExpressions.Regex.Split(enumName, @"(?=[A-Z])");
        return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)).Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }

    /// <summary>
    /// Convert SCREAMING_SNAKE_CASE to Title Case (e.g., "ATM_FEES" → "Atm Fees").
    /// Also handles PascalCase by converting to Title Case.
    /// </summary>
    public static string FormatDetailedCategory(string? categoryString)
    {
        if (string.IsNullOrWhiteSpace(categoryString))
            return "Uncategorized";

        // Handle SCREAMING_SNAKE_CASE
        if (categoryString.Contains('_'))
        {
            var parts = categoryString.Split('_');
            return string.Join(" ", parts.Select(p =>
                System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
        }

        // Handle PascalCase
        var pascalParts = System.Text.RegularExpressions.Regex.Split(categoryString, @"(?=[A-Z])");
        return string.Join(" ", pascalParts.Where(p => !string.IsNullOrEmpty(p)).Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }
}
