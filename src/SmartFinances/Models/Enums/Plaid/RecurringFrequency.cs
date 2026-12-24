namespace SmartFinances.Models.Enums.Plaid;

/// <summary>
/// Frequency of a recurring transaction stream.
/// </summary>
public enum RecurringFrequency
{
    /// <summary>Occurs approximately every week.</summary>
    Weekly,

    /// <summary>Occurs approximately every 2 weeks.</summary>
    Biweekly,

    /// <summary>Occurs approximately twice per month.</summary>
    SemiMonthly,

    /// <summary>Occurs approximately every month.</summary>
    Monthly,

    /// <summary>Occurs approximately every year.</summary>
    Annually,

    /// <summary>Does not fit any predefined frequency.</summary>
    Unknown
}
