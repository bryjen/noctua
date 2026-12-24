using PlaidTransaction = Going.Plaid.Entity.Transaction;
using SmartFinances.Models;
using SmartFinances.Models.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;
using SmartFinances.Services.Plaid.Parsing;

namespace SmartFinances.Services.Plaid.Sync;

/// <summary>
/// Maps Plaid transaction payloads directly into SmartFinances Transaction entities.
/// Owns category normalization and enum parsing for Plaid category fields.
/// Returns fully-typed Transaction objects ready for persistence (no intermediate WriteModel).
/// </summary>
public sealed class PlaidTransactionMapper(CategoryService categoryService)
{
    private readonly CategoryService _categoryService = categoryService;

    /// <summary>
    /// Converts a Plaid transaction payload directly into a Transaction entity.
    /// Parses categories, normalizes strings, handles type conversions at parse time.
    /// No hidden conversions or intermediate DTOs - transaction ready for DB insert/update.
    /// </summary>
    public Transaction MapTransaction(PlaidTransaction transaction)
    {
        var amount = transaction.Amount ?? 0m;
        var type = amount < 0 ? "Inflow" : "Outflow";

        // Parse dates once, store consistently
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

        var plaidPrimaryCategory = _categoryService.TryParsePrimaryCategory(rawPrimaryCategory, out var parsedPrimary)
            ? parsedPrimary
            : PlaidPrimaryCategory.Unknown;

        var plaidDetailedCategory = _categoryService.TryParseDetailedCategory(rawDetailedCategory, out var parsedDetailed)
            ? parsedDetailed
            : PlaidDetailedCategory.Unknown;

        // Return Transaction directly (Phase 2: remove WriteModel intermediary)
        return new Transaction
        {
            PlaidTransactionId = transaction.TransactionId ?? string.Empty,
            Date = dateTime,                                    // DateTime for DB
            Description = transaction.OriginalDescription ?? transaction.MerchantName ?? string.Empty,
            PlaidAccountId = transaction.AccountId ?? string.Empty,
            Category = category,
            PlaidCategory = new PersonalFinanceCategory
            {
                Primary = plaidPrimaryCategory,
                Detailed = plaidDetailedCategory,
                Confidence = MapConfidenceLevel(transaction.PersonalFinanceCategory?.ConfidenceLevel?.ToString()) ?? ConfidenceLevel.Low
            },
            Type = type,
            Amount = amount,
            Pending = transaction.Pending == true,             // bool (not int)
            AuthorizedDate = transaction.AuthorizedDate,       // DateOnly (not string)
            PaymentChannel = transaction.PaymentChannel?.ToString(),
            Currency = transaction.IsoCurrencyCode,
            DetailedCategory = detailedCategory,
            RawPrimaryCategory = rawPrimaryCategory,
            RawDetailedCategory = rawDetailedCategory
        };
    }

    private static string ToTitleCase(string value)
    {
        return string.Join(" ", value.Split('_').Select(w => w.Length == 0 ? w : char.ToUpper(w[0]) + w[1..].ToLower()));
    }

    private static ConfidenceLevel? MapConfidenceLevel(string? plaidConfidence)
    {
        return plaidConfidence?.ToLowerInvariant() switch
        {
            "low" => ConfidenceLevel.Low,
            "medium" => ConfidenceLevel.Medium,
            "high" => ConfidenceLevel.High,
            "very_high" => ConfidenceLevel.VeryHigh,
            _ => null
        };
    }
}
