namespace SmartFinances.Models.Enums.Shared;

/// <summary>
/// Confidence level for transaction categorization.
/// </summary>
public enum ConfidenceLevel
{
    /// <summary>Low confidence from Plaid auto-categorization.</summary>
    Low = 0,

    /// <summary>Medium confidence from Plaid auto-categorization.</summary>
    Medium = 1,

    /// <summary>High confidence from Plaid auto-categorization.</summary>
    High = 2,

    /// <summary>Very high confidence from Plaid auto-categorization.</summary>
    VeryHigh = 3,

    /// <summary>Manually set by user - highest confidence.</summary>
    ManuallySet = 4
}
