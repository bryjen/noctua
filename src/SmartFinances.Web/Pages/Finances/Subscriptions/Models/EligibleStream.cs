using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Web.Pages.Finances.Subscriptions.Models;

/// <summary>
/// A recurring outflow that counts toward subscription analytics, already normalized to a monthly cost.
/// Page-level view model shared by the analytics components; not persisted.
/// </summary>
/// <param name="Id">Recurring stream id.</param>
/// <param name="Name">Merchant name, falling back to the description.</param>
/// <param name="Frequency">Known (never Unknown) frequency.</param>
/// <param name="Category">Primary category display name.</param>
/// <param name="Amount">Average amount per occurrence.</param>
/// <param name="Monthly">Amount normalized to a monthly cost.</param>
/// <param name="NextDate">Predicted next charge date, if any.</param>
public sealed record EligibleStream(
    int Id,
    string Name,
    RecurringFrequency Frequency,
    string Category,
    decimal Amount,
    decimal Monthly,
    DateOnly? NextDate);
