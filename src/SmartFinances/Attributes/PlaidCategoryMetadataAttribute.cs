using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Attributes;

/// <summary>
/// Metadata attribute for PlaidDetailedCategory enum values.
/// Maps each detailed category to its parent primary category.
/// Used by PlaidCategoryCache for reflection-based hierarchy building.
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public class PlaidCategoryMetadataAttribute : Attribute
{
    public PlaidPrimaryCategory Primary { get; }

    public PlaidCategoryMetadataAttribute(PlaidPrimaryCategory primary)
    {
        Primary = primary;
    }
}
