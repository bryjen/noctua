using System.Text.RegularExpressions;
using SmartFinances.Models.Enums.Plaid;
using CategoryNode = SmartFinances.Models.CategoryNode;

namespace SmartFinances.Web.Services;

public static class CategoryTreeBuilder
{
    // Builds the full two-level category tree from the Plaid enum hierarchy.
    // Primary categories become parent nodes; detailed categories become children.
    public static List<Models.CategoryNode> Build()
    {
        var tree = new List<Models.CategoryNode>();

        var primaryCategories = Enum.GetValues(typeof(PlaidPrimaryCategory))
            .Cast<PlaidPrimaryCategory>()
            .Where(c => c != PlaidPrimaryCategory.Unknown);

        var detailedCategories = Enum.GetValues(typeof(PlaidDetailedCategory))
            .Cast<PlaidDetailedCategory>()
            .Where(c => c != PlaidDetailedCategory.Unknown)
            .ToList();

        foreach (var primary in primaryCategories)
        {
            var enumName = primary.ToString();
            var prefix = PascalToScreamingSnake(enumName);

            var parentNode = new Models.CategoryNode
            {
                Key = enumName.ToLower(),
                Title = PrettyPrintPascal(enumName),
                Children = [],
                IsExpanded = false,
                IsChecked = false
            };

            foreach (var detailed in detailedCategories.Where(c => c.ToString().StartsWith(prefix + "_")))
            {
                var detailedName = detailed.ToString();
                var subcategoryPart = detailedName[(prefix.Length + 1)..];

                parentNode.Children.Add(new Models.CategoryNode
                {
                    Key = detailedName,
                    Title = PrettyPrintSnake(subcategoryPart),
                    Children = [],
                    IsExpanded = false,
                    IsChecked = false
                });
            }

            tree.Add(parentNode);
        }

        return tree;
    }

    // Converts PascalCase to SCREAMING_SNAKE_CASE (e.g. FoodAndDrink → FOOD_AND_DRINK).
    private static string PascalToScreamingSnake(string input)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var ch in input)
        {
            if (char.IsUpper(ch) && sb.Length > 0) sb.Append('_');
            sb.Append(char.ToUpper(ch));
        }
        return sb.ToString();
    }

    // Converts PascalCase to a spaced title string (e.g. FoodAndDrink → "Food And Drink").
    private static string PrettyPrintPascal(string input)
    {
        var parts = Regex.Split(input, @"(?=[A-Z])");
        return string.Join(" ", parts
            .Where(p => !string.IsNullOrEmpty(p))
            .Select(p => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }

    // Converts SCREAMING_SNAKE_CASE to a spaced title string (e.g. COFFEE_SHOPS → "Coffee Shops").
    private static string PrettyPrintSnake(string input)
    {
        return string.Join(" ", input.Split('_')
            .Select(p => System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(p.ToLower())));
    }
}
