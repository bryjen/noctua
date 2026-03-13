using PlaidTransaction = Going.Plaid.Entity.Transaction;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Services.Plaid;

/// <summary>
/// Maps Plaid transaction payloads into SmartFinances write models used by persistence.
/// Owns category normalization and enum parsing for Plaid category fields.
/// </summary>
public sealed class PlaidTransactionMapper
{
    /// <summary>
    /// Converts a Plaid transaction payload into a write-ready model for insert/update.
    /// </summary>
    public PlaidTransactionWriteModel MapTransaction(PlaidTransaction transaction)
    {
        var amount = transaction.Amount ?? 0m;
        var type = amount < 0 ? "Inflow" : "Outflow";

        var date = transaction.Date ?? DateOnly.MinValue;
        var dateTime = date.ToDateTime(TimeOnly.MinValue);

#pragma warning disable CS0612
        var rawPrimaryCategory = transaction.PersonalFinanceCategory?.Primary?.ToString();
        var rawDetailedCategory = transaction.PersonalFinanceCategory?.Detailed?.ToString();
#pragma warning restore CS0612

        var category = rawPrimaryCategory is not null
            ? ToTitleCase(rawPrimaryCategory)
            : null;

        var detailedCategory = rawDetailedCategory is not null
            ? ToTitleCase(rawDetailedCategory)
            : null;

        var plaidPrimaryCategory = CategoryUtils.TryParsePrimaryCategory(rawPrimaryCategory, out var parsedPrimary)
            ? parsedPrimary
            : PlaidPrimaryCategory.Unknown;

        var plaidDetailedCategory = CategoryUtils.TryParseDetailedCategory(rawDetailedCategory, out var parsedDetailed)
            ? parsedDetailed
            : PlaidDetailedCategory.Unknown;

        return new PlaidTransactionWriteModel(
            transaction.TransactionId ?? string.Empty,
            date,
            dateTime,
            transaction.OriginalDescription ?? transaction.Name ?? string.Empty,
            transaction.AccountId ?? string.Empty,
            transaction.MerchantName,
            category,
            plaidPrimaryCategory.ToString(),
            type,
            amount,
            transaction.Pending == true ? 1 : 0,
            transaction.AuthorizedDate.HasValue ? transaction.AuthorizedDate.Value.ToString("yyyy-MM-dd") : null,
            transaction.PaymentChannel?.ToString(),
            transaction.IsoCurrencyCode,
            detailedCategory,
            CategoryUtils.ToPlaidCode(plaidDetailedCategory),
            rawPrimaryCategory,
            rawDetailedCategory,
            MapConfidenceLevel(transaction.PersonalFinanceCategory?.ConfidenceLevel?.ToString()),
            transaction.LogoUrl,
            transaction.Website,
            transaction.Name ?? string.Empty);
    }

    /// <summary>
    /// Backward-compatible alias for transaction mapping.
    /// </summary>
    public PlaidTransactionWriteModel MapAddedTransaction(PlaidTransaction transaction) => MapTransaction(transaction);

    private static string ToTitleCase(string value)
    {
        return string.Join(" ", value.Split('_').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..].ToLower()));
    }

    private static Models.ConfidenceLevel? MapConfidenceLevel(string? plaidConfidence)
    {
        return plaidConfidence?.ToLowerInvariant() switch
        {
            "low" => Models.ConfidenceLevel.Low,
            "medium" => Models.ConfidenceLevel.Medium,
            "high" => Models.ConfidenceLevel.High,
            "very_high" => Models.ConfidenceLevel.VeryHigh,
            _ => null
        };
    }
}

/// <summary>
/// Persistence write model for inserting a single Plaid transaction into the local Transactions table.
/// This model is intentionally specific to Plaid sync writes.
/// </summary>
public sealed record PlaidTransactionWriteModel(
    string TransactionId,
    DateOnly Date,
    DateTime DateTime,
    string Description,
    string AccountId,
    string? Merchant,
    string? Category,
    string PlaidPrimaryCategory,
    string Type,
    decimal Amount,
    int Pending,
    string? AuthorizedDate,
    string? PaymentChannel,
    string? Currency,
    string? DetailedCategory,
    string PlaidDetailedCategory,
    string? RawPrimaryCategory,
    string? RawDetailedCategory,
    Models.ConfidenceLevel? ConfidenceLevel,
    string? LogoUrl,
    string? Website,
    string? Name);
