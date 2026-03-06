namespace SmartFinances.Web.Models.Plaid;

public static class CategoryUtils
{
    public static bool TryParsePrimaryCategory(string? plaidPrimaryCategory, out PlaidPrimaryCategory category)
    {
        category = PlaidPrimaryCategory.Unknown;

        if (string.IsNullOrWhiteSpace(plaidPrimaryCategory))
        {
            return false;
        }

        var normalized = NormalizePlaidCode(plaidPrimaryCategory);

        category = normalized switch
        {
            "INCOME" => PlaidPrimaryCategory.Income,
            "TRANSFER_IN" => PlaidPrimaryCategory.TransferIn,
            "TRANSFER_OUT" => PlaidPrimaryCategory.TransferOut,
            "LOAN_PAYMENTS" => PlaidPrimaryCategory.LoanPayments,
            "BANK_FEES" => PlaidPrimaryCategory.BankFees,
            "ENTERTAINMENT" => PlaidPrimaryCategory.Entertainment,
            "FOOD_AND_DRINK" => PlaidPrimaryCategory.FoodAndDrink,
            "GENERAL_MERCHANDISE" => PlaidPrimaryCategory.GeneralMerchandise,
            "HOME_IMPROVEMENT" => PlaidPrimaryCategory.HomeImprovement,
            "MEDICAL" => PlaidPrimaryCategory.Medical,
            "PERSONAL_CARE" => PlaidPrimaryCategory.PersonalCare,
            "GENERAL_SERVICES" => PlaidPrimaryCategory.GeneralServices,
            "GOVERNMENT_AND_NON_PROFIT" => PlaidPrimaryCategory.GovernmentAndNonProfit,
            "TRANSPORTATION" => PlaidPrimaryCategory.Transportation,
            "TRAVEL" => PlaidPrimaryCategory.Travel,
            "RENT_AND_UTILITIES" => PlaidPrimaryCategory.RentAndUtilities,
            _ => PlaidPrimaryCategory.Unknown
        };

        return category != PlaidPrimaryCategory.Unknown;
    }

    public static bool TryParseDetailedCategory(string? plaidDetailedCategory, out PlaidDetailedCategory category)
    {
        category = PlaidDetailedCategory.Unknown;

        if (string.IsNullOrWhiteSpace(plaidDetailedCategory))
        {
            return false;
        }

        var normalized = NormalizePlaidCode(plaidDetailedCategory);

        if (!Enum.TryParse(normalized, ignoreCase: false, out PlaidDetailedCategory parsed))
        {
            return false;
        }

        if (!Enum.IsDefined(parsed) || parsed == PlaidDetailedCategory.Unknown)
        {
            return false;
        }

        category = parsed;
        return true;
    }

    public static PlaidPrimaryCategory GetPrimaryCategory(PlaidDetailedCategory detailedCategory)
    {
        if (detailedCategory == PlaidDetailedCategory.Unknown)
        {
            return PlaidPrimaryCategory.Unknown;
        }

        var code = detailedCategory.ToString();

        if (code.StartsWith("INCOME_", StringComparison.Ordinal)) return PlaidPrimaryCategory.Income;
        if (code.StartsWith("TRANSFER_IN_", StringComparison.Ordinal)) return PlaidPrimaryCategory.TransferIn;
        if (code.StartsWith("TRANSFER_OUT_", StringComparison.Ordinal)) return PlaidPrimaryCategory.TransferOut;
        if (code.StartsWith("LOAN_PAYMENTS_", StringComparison.Ordinal)) return PlaidPrimaryCategory.LoanPayments;
        if (code.StartsWith("BANK_FEES_", StringComparison.Ordinal)) return PlaidPrimaryCategory.BankFees;
        if (code.StartsWith("ENTERTAINMENT_", StringComparison.Ordinal)) return PlaidPrimaryCategory.Entertainment;
        if (code.StartsWith("FOOD_AND_DRINK_", StringComparison.Ordinal)) return PlaidPrimaryCategory.FoodAndDrink;
        if (code.StartsWith("GENERAL_MERCHANDISE_", StringComparison.Ordinal)) return PlaidPrimaryCategory.GeneralMerchandise;
        if (code.StartsWith("HOME_IMPROVEMENT_", StringComparison.Ordinal)) return PlaidPrimaryCategory.HomeImprovement;
        if (code.StartsWith("MEDICAL_", StringComparison.Ordinal)) return PlaidPrimaryCategory.Medical;
        if (code.StartsWith("PERSONAL_CARE_", StringComparison.Ordinal)) return PlaidPrimaryCategory.PersonalCare;
        if (code.StartsWith("GENERAL_SERVICES_", StringComparison.Ordinal)) return PlaidPrimaryCategory.GeneralServices;
        if (code.StartsWith("GOVERNMENT_AND_NON_PROFIT_", StringComparison.Ordinal)) return PlaidPrimaryCategory.GovernmentAndNonProfit;
        if (code.StartsWith("TRANSPORTATION_", StringComparison.Ordinal)) return PlaidPrimaryCategory.Transportation;
        if (code.StartsWith("TRAVEL_", StringComparison.Ordinal)) return PlaidPrimaryCategory.Travel;
        if (code.StartsWith("RENT_AND_UTILITIES_", StringComparison.Ordinal)) return PlaidPrimaryCategory.RentAndUtilities;

        return PlaidPrimaryCategory.Unknown;
    }

    public static string ToPlaidCode(PlaidPrimaryCategory category)
    {
        return category switch
        {
            PlaidPrimaryCategory.Income => "INCOME",
            PlaidPrimaryCategory.TransferIn => "TRANSFER_IN",
            PlaidPrimaryCategory.TransferOut => "TRANSFER_OUT",
            PlaidPrimaryCategory.LoanPayments => "LOAN_PAYMENTS",
            PlaidPrimaryCategory.BankFees => "BANK_FEES",
            PlaidPrimaryCategory.Entertainment => "ENTERTAINMENT",
            PlaidPrimaryCategory.FoodAndDrink => "FOOD_AND_DRINK",
            PlaidPrimaryCategory.GeneralMerchandise => "GENERAL_MERCHANDISE",
            PlaidPrimaryCategory.HomeImprovement => "HOME_IMPROVEMENT",
            PlaidPrimaryCategory.Medical => "MEDICAL",
            PlaidPrimaryCategory.PersonalCare => "PERSONAL_CARE",
            PlaidPrimaryCategory.GeneralServices => "GENERAL_SERVICES",
            PlaidPrimaryCategory.GovernmentAndNonProfit => "GOVERNMENT_AND_NON_PROFIT",
            PlaidPrimaryCategory.Transportation => "TRANSPORTATION",
            PlaidPrimaryCategory.Travel => "TRAVEL",
            PlaidPrimaryCategory.RentAndUtilities => "RENT_AND_UTILITIES",
            _ => "UNKNOWN"
        };
    }

    public static string ToPlaidCode(PlaidDetailedCategory category)
    {
        return category == PlaidDetailedCategory.Unknown ? "UNKNOWN" : category.ToString();
    }

    private static string NormalizePlaidCode(string input)
    {
        return input.Trim().Replace('-', '_').Replace(' ', '_').ToUpperInvariant();
    }
}
