using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Services.Plaid.Parsing;

public static class AccountTypeParser
{
    public static bool TryParseAccountType(string? value, out AccountType result)
    {
        result = AccountType.Unknown;
        if (string.IsNullOrWhiteSpace(value)) return false;

        result = value.ToLowerInvariant() switch
        {
            "depository"  => AccountType.Depository,
            "credit"      => AccountType.Credit,
            "loan"        => AccountType.Loan,
            "investment"  => AccountType.Investment,
            "payroll"     => AccountType.Payroll,
            "other"       => AccountType.Other,
            _             => AccountType.Unknown
        };

        return result != AccountType.Unknown;
    }

    public static bool TryParseAccountSubtype(string? value, out AccountSubtype result)
        => AccountTypeCache.TryParseAccountSubtype(value, out result);

    public static bool TryParseAccountSubtype(AccountType accountType, string? value, out AccountSubtype result)
        => AccountTypeCache.TryParseAccountSubtype(accountType, value, out result);

    public static string ToDisplayString(this AccountType type) => type switch
    {
        AccountType.Depository  => "Depository",
        AccountType.Credit      => "Credit",
        AccountType.Loan        => "Loan",
        AccountType.Investment  => "Investment",
        AccountType.Payroll     => "Payroll",
        AccountType.Other       => "Other",
        _                       => "Unknown"
    };

    public static string ToDisplayString(this AccountSubtype subtype)
        => AccountTypeCache.GetDisplayName(subtype);

    public static NetClassification Classify(AccountType type) => type switch
    {
        AccountType.Depository  => NetClassification.Asset,
        AccountType.Investment  => NetClassification.Asset,
        AccountType.Payroll     => NetClassification.Asset,
        AccountType.Credit      => NetClassification.Liability,
        AccountType.Loan        => NetClassification.Liability,
        _                       => NetClassification.Unknown
    };

    public static string ToDisplayString(this NetClassification classification) => classification switch
    {
        NetClassification.Asset     => "Asset",
        NetClassification.Liability => "Liability",
        _                           => "Unknown"
    };
}

