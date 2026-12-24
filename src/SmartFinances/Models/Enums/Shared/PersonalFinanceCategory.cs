using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Models.Enums.Shared;

/// <summary>
/// Value object representing a Plaid personal finance category with confidence level.
/// Consolidates category data (primary, detailed, confidence) into a single cohesive type.
/// </summary>
public readonly record struct PersonalFinanceCategory
{
    public PlaidPrimaryCategory Primary { get; init; }
    public PlaidDetailedCategory Detailed { get; init; }
    public ConfidenceLevel Confidence { get; init; }

    public PersonalFinanceCategory()
    {
        Primary = PlaidPrimaryCategory.Unknown;
        Detailed = PlaidDetailedCategory.Unknown;
        Confidence = ConfidenceLevel.Low;
    }

    public PersonalFinanceCategory(
        PlaidPrimaryCategory primary,
        PlaidDetailedCategory detailed,
        ConfidenceLevel confidence)
    {
        Primary = primary;
        Detailed = detailed;
        Confidence = confidence;
    }

    public static PersonalFinanceCategory Unknown => new()
    {
        Primary = PlaidPrimaryCategory.Unknown,
        Detailed = PlaidDetailedCategory.Unknown,
        Confidence = ConfidenceLevel.Low
    };

    public bool IsUnknown => Primary == PlaidPrimaryCategory.Unknown;
}
