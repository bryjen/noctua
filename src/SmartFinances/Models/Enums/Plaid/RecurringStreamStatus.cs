namespace SmartFinances.Models.Enums.Plaid;

/// <summary>
/// Status of a recurring transaction stream.
/// </summary>
public enum RecurringStreamStatus
{
    /// <summary>Stream status cannot be determined.</summary>
    Unknown,

    /// <summary>Stream has at least 3 transactions on a regular cadence (or 2 for annual).</summary>
    Mature,

    /// <summary>Stream is newly detected but hasn't met maturity requirements yet.</summary>
    EarlyDetection,

    /// <summary>Previously early-detected stream with no transactions at predicted date.</summary>
    Tombstoned
}
