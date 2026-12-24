using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Plaid;

namespace SmartFinances.Web.Pages.Debug.Components;

using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;

public partial class CategoryTree : ComponentBase
{
    private List<CategoryNode> _treeNodes = [];
    private List<string> _selectedKeys = [];

    protected override void OnInitialized()
    {
        _treeNodes = BuildCategoryTree();
    }

    private void OnSelectionChanged(List<string> selectedKeys)
    {
        _selectedKeys = selectedKeys;
    }

    /// <summary>
    /// Build a hierarchical tree from Plaid categories.
    /// Each PlaidPrimaryCategory becomes a parent node; detailed categories matching that primary become leaf children.
    /// </summary>
    private static List<CategoryNode> BuildCategoryTree()
    {
        var tree = new List<CategoryNode>();
        var detailedCategories = Enum.GetValues(typeof(PlaidDetailedCategory))
            .Cast<PlaidDetailedCategory>()
            .Where(c => c != PlaidDetailedCategory.Unknown)
            .ToList();

        // Iterate through primary categories and find matching detailed categories
        var primaryCategories = Enum.GetValues(typeof(PlaidPrimaryCategory))
            .Cast<PlaidPrimaryCategory>()
            .Where(c => c != PlaidPrimaryCategory.Unknown)
            .ToList();

        foreach (var primary in primaryCategories)
        {
            // Convert enum name to SCREAMING_SNAKE_CASE prefix (e.g., BankFees → BANK_FEES)
            var primaryEnumName = primary.ToString();
            var primaryPrefix = PascalToScreamingSnake(primaryEnumName);

            var parentNode = new CategoryNode
            {
                Key = primaryEnumName.ToLower(),
                Title = PrettyPrintPrimaryCategory(primaryEnumName),
                Children = [],
                IsExpanded = false,
                IsChecked = false
            };

            // Find all detailed categories starting with this primary's prefix
            var matchingDetailed = detailedCategories
                .Where(c => c.ToString().StartsWith(primaryPrefix + "_"))
                .ToList();

            // Create leaf nodes, removing the primary prefix from the display
            foreach (var detailed in matchingDetailed)
            {
                var detailedName = detailed.ToString();
                // Remove the primary prefix to get just the subcategory part
                var subcategoryPart = detailedName.Substring(primaryPrefix.Length + 1);

                var childNode = new CategoryNode
                {
                    Key = detailedName,
                    Title = PrettyPrintCategory(subcategoryPart),
                    Children = [],
                    IsExpanded = false,
                    IsChecked = false
                };
                parentNode.Children.Add(childNode);
            }

            tree.Add(parentNode);
        }

        return tree;
    }

    /// <summary>
    /// Convert PascalCase to SCREAMING_SNAKE_CASE (e.g., "BankFees" → "BANK_FEES").
    /// </summary>
    private static string PascalToScreamingSnake(string input)
    {
        var result = new System.Text.StringBuilder();
        foreach (var ch in input)
        {
            if (char.IsUpper(ch) && result.Length > 0)
                result.Append('_');
            result.Append(char.ToUpper(ch));
        }
        return result.ToString();
    }

    /// <summary>
    /// Convert PascalCase enum names to Title Case (e.g., "GovernmentAndNonProfit" → "Government And Non Profit").
    /// </summary>
    private static string PrettyPrintPrimaryCategory(string enumName)
    {
        var parts = System.Text.RegularExpressions.Regex.Split(enumName, @"(?=[A-Z])");
        return string.Join(" ", parts.Where(p => !string.IsNullOrEmpty(p)).Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }

    /// <summary>
    /// Convert SCREAMING_SNAKE_CASE to Title Case (e.g., "ATM_FEES" → "Atm Fees").
    /// </summary>
    private static string PrettyPrintCategory(string categoryString)
    {
        var parts = categoryString.Split('_');
        return string.Join(" ", parts.Select(p =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }
}



