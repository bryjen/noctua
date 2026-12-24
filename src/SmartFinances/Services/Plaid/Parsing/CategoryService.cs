using System.Reflection;
using SmartFinances.Attributes;
using SmartFinances.Models.Enums.Plaid;

namespace SmartFinances.Services.Plaid.Parsing;

/// <summary>
/// Consolidated service for Plaid category parsing and formatting.
/// Combines PlaidCategoryCache, PlaidCategoryFormatter, and CategoryParser functionality.
/// 
/// Compile-once lookup tables for parsing, cached forever on first access.
/// Provides both parsing (string → enum) and formatting (enum → display string) capabilities.
/// </summary>
public sealed class CategoryService
{
    // Lazy-initialized dictionaries: built once on first access, then reused
    private static readonly Lazy<Dictionary<string, PlaidPrimaryCategory>> PrimaryLookup
        = new(BuildPrimaryLookup);

    private static readonly Lazy<Dictionary<string, PlaidDetailedCategory>> DetailedLookup
        = new(BuildDetailedLookup);

    private static readonly Lazy<Dictionary<PlaidDetailedCategory, PlaidPrimaryCategory>> DetailToPrimaryLookup
        = new(BuildDetailToPrimaryLookup);

    // ──────────────────────────────────────────────────────────────────────────
    // Public API - Parsing Methods
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Parses a Plaid primary category string to its corresponding enum value.
    /// Case-insensitive matching with space/dash normalization.
    /// </summary>
    public bool TryParsePrimaryCategory(string? input, out PlaidPrimaryCategory result)
    {
        result = PlaidPrimaryCategory.Unknown;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        return PrimaryLookup.Value.TryGetValue(NormalizePlaidCode(input), out result);
    }

    /// <summary>
    /// Parses a Plaid detailed category string to its corresponding enum value.
    /// Case-insensitive matching with space/dash normalization.
    /// </summary>
    public bool TryParseDetailedCategory(string? input, out PlaidDetailedCategory result)
    {
        result = PlaidDetailedCategory.Unknown;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        return DetailedLookup.Value.TryGetValue(NormalizePlaidCode(input), out result);
    }

    /// <summary>
    /// Given a detailed category enum value, returns its parent primary category.
    /// Uses cached metadata from PlaidCategoryMetadataAttribute.
    /// O(1) lookup.
    /// </summary>
    public PlaidPrimaryCategory GetPrimaryForDetailed(PlaidDetailedCategory detailed)
    {
        if (detailed == PlaidDetailedCategory.Unknown)
            return PlaidPrimaryCategory.Unknown;

        return DetailToPrimaryLookup.Value.TryGetValue(detailed, out var primary)
            ? primary
            : PlaidPrimaryCategory.Unknown;
    }

    /// <summary>
    /// Given a detailed category enum value, returns its parent primary category.
    /// Infers mapping from enum name prefixes (legacy CategoryParser method).
    /// </summary>
    public PlaidPrimaryCategory GetPrimaryCategory(PlaidDetailedCategory detailedCategory)
    {
        if (detailedCategory == PlaidDetailedCategory.Unknown)
            return PlaidPrimaryCategory.Unknown;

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

    /// <summary>
    /// Converts primary category enum to Plaid API string code.
    /// </summary>
    public string ToPlaidCode(PlaidPrimaryCategory category)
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

    /// <summary>
    /// Converts detailed category enum to Plaid API string code.
    /// </summary>
    public string ToPlaidCode(PlaidDetailedCategory category)
    {
        return category == PlaidDetailedCategory.Unknown ? "UNKNOWN" : category.ToString();
    }

    // ──────────────────────────────────────────────────────────────────────────
    // Public API - Formatting Methods
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Formats a primary category enum to a display-friendly string.
    /// E.g., PlaidPrimaryCategory.Income → "Income"
    /// </summary>
    public string Format(PlaidPrimaryCategory category) => category switch
    {
        PlaidPrimaryCategory.Income => "Income",
        PlaidPrimaryCategory.TransferIn => "Transfer In",
        PlaidPrimaryCategory.TransferOut => "Transfer Out",
        PlaidPrimaryCategory.LoanPayments => "Loan Payments",
        PlaidPrimaryCategory.BankFees => "Bank Fees",
        PlaidPrimaryCategory.Entertainment => "Entertainment",
        PlaidPrimaryCategory.FoodAndDrink => "Food & Drink",
        PlaidPrimaryCategory.GeneralMerchandise => "General Merchandise",
        PlaidPrimaryCategory.HomeImprovement => "Home Improvement",
        PlaidPrimaryCategory.Medical => "Medical",
        PlaidPrimaryCategory.PersonalCare => "Personal Care",
        PlaidPrimaryCategory.GeneralServices => "General Services",
        PlaidPrimaryCategory.GovernmentAndNonProfit => "Government & Non-Profit",
        PlaidPrimaryCategory.Transportation => "Transportation",
        PlaidPrimaryCategory.Travel => "Travel",
        PlaidPrimaryCategory.RentAndUtilities => "Rent & Utilities",
        _ => "Unknown"
    };

    /// <summary>
    /// Formats a detailed category enum to a display-friendly string.
    /// E.g., PlaidDetailedCategory.INCOME_DIVIDENDS → "Dividends"
    /// </summary>
    public string Format(PlaidDetailedCategory category) => category switch
    {
        // INCOME
        PlaidDetailedCategory.INCOME_DIVIDENDS => "Dividends",
        PlaidDetailedCategory.INCOME_INTEREST_EARNED => "Interest Earned",
        PlaidDetailedCategory.INCOME_RETIREMENT_PENSION => "Retirement & Pension",
        PlaidDetailedCategory.INCOME_TAX_REFUND => "Tax Refund",
        PlaidDetailedCategory.INCOME_UNEMPLOYMENT => "Unemployment",
        PlaidDetailedCategory.INCOME_WAGES => "Wages",
        PlaidDetailedCategory.INCOME_OTHER_INCOME => "Other Income",

        // TRANSFER_IN
        PlaidDetailedCategory.TRANSFER_IN_CASH_ADVANCES_AND_LOANS => "Cash Advances & Loans",
        PlaidDetailedCategory.TRANSFER_IN_DEPOSIT => "Deposit",
        PlaidDetailedCategory.TRANSFER_IN_INVESTMENT_AND_RETIREMENT_FUNDS => "Investment & Retirement Funds",
        PlaidDetailedCategory.TRANSFER_IN_SAVINGS => "Savings Transfer",
        PlaidDetailedCategory.TRANSFER_IN_ACCOUNT_TRANSFER => "Account Transfer",
        PlaidDetailedCategory.TRANSFER_IN_OTHER_TRANSFER_IN => "Other Transfer In",

        // TRANSFER_OUT
        PlaidDetailedCategory.TRANSFER_OUT_INVESTMENT_AND_RETIREMENT_FUNDS => "Investment & Retirement Funds",
        PlaidDetailedCategory.TRANSFER_OUT_SAVINGS => "Savings Transfer",
        PlaidDetailedCategory.TRANSFER_OUT_WITHDRAWAL => "Withdrawal",
        PlaidDetailedCategory.TRANSFER_OUT_ACCOUNT_TRANSFER => "Account Transfer",
        PlaidDetailedCategory.TRANSFER_OUT_OTHER_TRANSFER_OUT => "Other Transfer Out",

        // LOAN_PAYMENTS
        PlaidDetailedCategory.LOAN_PAYMENTS_CAR_PAYMENT => "Car Payment",
        PlaidDetailedCategory.LOAN_PAYMENTS_CREDIT_CARD_PAYMENT => "Credit Card Payment",
        PlaidDetailedCategory.LOAN_PAYMENTS_PERSONAL_LOAN_PAYMENT => "Personal Loan Payment",
        PlaidDetailedCategory.LOAN_PAYMENTS_MORTGAGE_PAYMENT => "Mortgage Payment",
        PlaidDetailedCategory.LOAN_PAYMENTS_STUDENT_LOAN_PAYMENT => "Student Loan Payment",
        PlaidDetailedCategory.LOAN_PAYMENTS_OTHER_PAYMENT => "Other Payment",

        // BANK_FEES
        PlaidDetailedCategory.BANK_FEES_ATM_FEES => "ATM Fees",
        PlaidDetailedCategory.BANK_FEES_FOREIGN_TRANSACTION_FEES => "Foreign Transaction Fees",
        PlaidDetailedCategory.BANK_FEES_INSUFFICIENT_FUNDS => "Insufficient Funds",
        PlaidDetailedCategory.BANK_FEES_INTEREST_CHARGE => "Interest Charge",
        PlaidDetailedCategory.BANK_FEES_OVERDRAFT_FEES => "Overdraft Fees",
        PlaidDetailedCategory.BANK_FEES_OTHER_BANK_FEES => "Other Bank Fees",

        // ENTERTAINMENT
        PlaidDetailedCategory.ENTERTAINMENT_CASINOS_AND_GAMBLING => "Casinos & Gambling",
        PlaidDetailedCategory.ENTERTAINMENT_MUSIC_AND_AUDIO => "Music & Audio",
        PlaidDetailedCategory.ENTERTAINMENT_SPORTING_EVENTS_AMUSEMENT_PARKS_AND_MUSEUMS => "Sporting Events & Venues",
        PlaidDetailedCategory.ENTERTAINMENT_TV_AND_MOVIES => "TV & Movies",
        PlaidDetailedCategory.ENTERTAINMENT_VIDEO_GAMES => "Video Games",
        PlaidDetailedCategory.ENTERTAINMENT_OTHER_ENTERTAINMENT => "Other Entertainment",

        // FOOD_AND_DRINK
        PlaidDetailedCategory.FOOD_AND_DRINK_BEER_WINE_AND_LIQUOR => "Alcohol",
        PlaidDetailedCategory.FOOD_AND_DRINK_COFFEE => "Coffee & Tea",
        PlaidDetailedCategory.FOOD_AND_DRINK_FAST_FOOD => "Fast Food",
        PlaidDetailedCategory.FOOD_AND_DRINK_GROCERIES => "Groceries",
        PlaidDetailedCategory.FOOD_AND_DRINK_RESTAURANT => "Restaurant",
        PlaidDetailedCategory.FOOD_AND_DRINK_VENDING_MACHINES => "Vending Machine",
        PlaidDetailedCategory.FOOD_AND_DRINK_OTHER_FOOD_AND_DRINK => "Other Food & Drink",

        // GENERAL_MERCHANDISE
        PlaidDetailedCategory.GENERAL_MERCHANDISE_BOOKSTORES_AND_NEWSSTANDS => "Books & News",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_CLOTHING_AND_ACCESSORIES => "Clothing & Accessories",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_CONVENIENCE_STORES => "Convenience Store",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_DEPARTMENT_STORES => "Department Store",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_DISCOUNT_STORES => "Discount Store",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_ELECTRONICS => "Electronics",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_GIFTS_AND_NOVELTIES => "Gifts & Novelties",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_OFFICE_SUPPLIES => "Office Supplies",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_ONLINE_MARKETPLACES => "Online Marketplace",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_PET_SUPPLIES => "Pet Supplies",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_SPORTING_GOODS => "Sporting Goods",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_SUPERSTORES => "Superstore",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_TOBACCO_AND_VAPE => "Tobacco & Vaping",
        PlaidDetailedCategory.GENERAL_MERCHANDISE_OTHER_GENERAL_MERCHANDISE => "Other Merchandise",

        // HOME_IMPROVEMENT
        PlaidDetailedCategory.HOME_IMPROVEMENT_FURNITURE => "Furniture",
        PlaidDetailedCategory.HOME_IMPROVEMENT_HARDWARE => "Hardware",
        PlaidDetailedCategory.HOME_IMPROVEMENT_REPAIR_AND_MAINTENANCE => "Repair & Maintenance",
        PlaidDetailedCategory.HOME_IMPROVEMENT_SECURITY => "Security",
        PlaidDetailedCategory.HOME_IMPROVEMENT_OTHER_HOME_IMPROVEMENT => "Other Home Improvement",

        // MEDICAL
        PlaidDetailedCategory.MEDICAL_DENTAL_CARE => "Dental",
        PlaidDetailedCategory.MEDICAL_EYE_CARE => "Eye Care",
        PlaidDetailedCategory.MEDICAL_NURSING_CARE => "Nursing Care",
        PlaidDetailedCategory.MEDICAL_PHARMACIES_AND_SUPPLEMENTS => "Pharmacy",
        PlaidDetailedCategory.MEDICAL_PRIMARY_CARE => "Primary Care",
        PlaidDetailedCategory.MEDICAL_VETERINARY_SERVICES => "Veterinary",
        PlaidDetailedCategory.MEDICAL_OTHER_MEDICAL => "Other Medical",

        // PERSONAL_CARE
        PlaidDetailedCategory.PERSONAL_CARE_GYMS_AND_FITNESS_CENTERS => "Gym & Fitness",
        PlaidDetailedCategory.PERSONAL_CARE_HAIR_AND_BEAUTY => "Hair & Beauty",
        PlaidDetailedCategory.PERSONAL_CARE_LAUNDRY_AND_DRY_CLEANING => "Laundry & Dry Cleaning",
        PlaidDetailedCategory.PERSONAL_CARE_OTHER_PERSONAL_CARE => "Other Personal Care",

        // GENERAL_SERVICES
        PlaidDetailedCategory.GENERAL_SERVICES_ACCOUNTING_AND_FINANCIAL_PLANNING => "Accounting & Financial",
        PlaidDetailedCategory.GENERAL_SERVICES_AUTOMOTIVE => "Automotive Service",
        PlaidDetailedCategory.GENERAL_SERVICES_CHILDCARE => "Childcare",
        PlaidDetailedCategory.GENERAL_SERVICES_CONSULTING_AND_LEGAL => "Consulting & Legal",
        PlaidDetailedCategory.GENERAL_SERVICES_EDUCATION => "Education",
        PlaidDetailedCategory.GENERAL_SERVICES_INSURANCE => "Insurance",
        PlaidDetailedCategory.GENERAL_SERVICES_POSTAGE_AND_SHIPPING => "Postage & Shipping",
        PlaidDetailedCategory.GENERAL_SERVICES_STORAGE => "Storage",
        PlaidDetailedCategory.GENERAL_SERVICES_OTHER_GENERAL_SERVICES => "Other Services",

        // GOVERNMENT_AND_NON_PROFIT
        PlaidDetailedCategory.GOVERNMENT_AND_NON_PROFIT_DONATIONS => "Donations",
        PlaidDetailedCategory.GOVERNMENT_AND_NON_PROFIT_GOVERNMENT_DEPARTMENTS_AND_AGENCIES => "Government Dept.",
        PlaidDetailedCategory.GOVERNMENT_AND_NON_PROFIT_TAX_PAYMENT => "Tax Payment",
        PlaidDetailedCategory.GOVERNMENT_AND_NON_PROFIT_OTHER_GOVERNMENT_AND_NON_PROFIT => "Other Government",

        // TRANSPORTATION
        PlaidDetailedCategory.TRANSPORTATION_BIKES_AND_SCOOTERS => "Bikes & Scooters",
        PlaidDetailedCategory.TRANSPORTATION_GAS => "Gas",
        PlaidDetailedCategory.TRANSPORTATION_PARKING => "Parking",
        PlaidDetailedCategory.TRANSPORTATION_PUBLIC_TRANSIT => "Public Transit",
        PlaidDetailedCategory.TRANSPORTATION_TAXIS_AND_RIDE_SHARES => "Taxis & Rideshare",
        PlaidDetailedCategory.TRANSPORTATION_TOLLS => "Tolls",
        PlaidDetailedCategory.TRANSPORTATION_OTHER_TRANSPORTATION => "Other Transportation",

        // TRAVEL
        PlaidDetailedCategory.TRAVEL_FLIGHTS => "Flights",
        PlaidDetailedCategory.TRAVEL_LODGING => "Lodging",
        PlaidDetailedCategory.TRAVEL_RENTAL_CARS => "Rental Car",
        PlaidDetailedCategory.TRAVEL_OTHER_TRAVEL => "Other Travel",

        // RENT_AND_UTILITIES
        PlaidDetailedCategory.RENT_AND_UTILITIES_GAS_AND_ELECTRICITY => "Gas & Electricity",
        PlaidDetailedCategory.RENT_AND_UTILITIES_INTERNET_AND_CABLE => "Internet & Cable",
        PlaidDetailedCategory.RENT_AND_UTILITIES_RENT => "Rent",
        PlaidDetailedCategory.RENT_AND_UTILITIES_SEWAGE_AND_WASTE_MANAGEMENT => "Sewage & Waste",
        PlaidDetailedCategory.RENT_AND_UTILITIES_TELEPHONE => "Phone",
        PlaidDetailedCategory.RENT_AND_UTILITIES_WATER => "Water",
        PlaidDetailedCategory.RENT_AND_UTILITIES_OTHER_UTILITIES => "Other Utilities",

        _ => "Unknown"
    };

    // ──────────────────────────────────────────────────────────────────────────
    // Private: Lazy initialization via reflection and lookups
    // ──────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Builds the primary category lookup: maps Plaid string codes to enum values.
    /// Hard-coded once (not generated) to match Plaid's documented primary categories.
    /// </summary>
    private static Dictionary<string, PlaidPrimaryCategory> BuildPrimaryLookup()
    {
        return new(StringComparer.OrdinalIgnoreCase)
        {
            ["INCOME"] = PlaidPrimaryCategory.Income,
            ["TRANSFER_IN"] = PlaidPrimaryCategory.TransferIn,
            ["TRANSFER_OUT"] = PlaidPrimaryCategory.TransferOut,
            ["LOAN_PAYMENTS"] = PlaidPrimaryCategory.LoanPayments,
            ["BANK_FEES"] = PlaidPrimaryCategory.BankFees,
            ["ENTERTAINMENT"] = PlaidPrimaryCategory.Entertainment,
            ["FOOD_AND_DRINK"] = PlaidPrimaryCategory.FoodAndDrink,
            ["GENERAL_MERCHANDISE"] = PlaidPrimaryCategory.GeneralMerchandise,
            ["HOME_IMPROVEMENT"] = PlaidPrimaryCategory.HomeImprovement,
            ["MEDICAL"] = PlaidPrimaryCategory.Medical,
            ["PERSONAL_CARE"] = PlaidPrimaryCategory.PersonalCare,
            ["GENERAL_SERVICES"] = PlaidPrimaryCategory.GeneralServices,
            ["GOVERNMENT_AND_NON_PROFIT"] = PlaidPrimaryCategory.GovernmentAndNonProfit,
            ["TRANSPORTATION"] = PlaidPrimaryCategory.Transportation,
            ["TRAVEL"] = PlaidPrimaryCategory.Travel,
            ["RENT_AND_UTILITIES"] = PlaidPrimaryCategory.RentAndUtilities,
        };
    }

    /// <summary>
    /// Builds the detailed category lookup: reflects over enum values and creates string→enum mapping.
    /// Case-insensitive for resilience (though enum names should be uppercase).
    /// </summary>
    private static Dictionary<string, PlaidDetailedCategory> BuildDetailedLookup()
    {
        var result = new Dictionary<string, PlaidDetailedCategory>(StringComparer.OrdinalIgnoreCase);

        foreach (var field in typeof(PlaidDetailedCategory).GetFields(
            BindingFlags.Public | BindingFlags.Static))
        {
            if (Enum.TryParse<PlaidDetailedCategory>(field.Name, out var value))
            {
                result[field.Name] = value;
            }
        }

        return result;
    }

    /// <summary>
    /// Builds the detail-to-primary mapping via reflection on PlaidCategoryMetadataAttribute.
    /// Each detailed category is annotated with its parent primary category.
    /// Missing annotations will be caught at startup (debug assertion).
    /// </summary>
    private static Dictionary<PlaidDetailedCategory, PlaidPrimaryCategory> BuildDetailToPrimaryLookup()
    {
        var result = new Dictionary<PlaidDetailedCategory, PlaidPrimaryCategory>();

        foreach (var field in typeof(PlaidDetailedCategory).GetFields(
            BindingFlags.Public | BindingFlags.Static))
        {
            if (Enum.TryParse<PlaidDetailedCategory>(field.Name, out var detailValue)
                && detailValue != PlaidDetailedCategory.Unknown)
            {
                var attr = field.GetCustomAttribute<PlaidCategoryMetadataAttribute>();
                if (attr != null)
                {
                    result[detailValue] = attr.Primary;
                }
                else
                {
                    System.Diagnostics.Debug.Fail(
                        $"PlaidDetailedCategory.{field.Name} is missing [PlaidCategoryMetadata] attribute. " +
                        $"Add the attribute with the appropriate primary category before shipping.");
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Normalizes Plaid category strings: spaces and dashes become underscores, uppercase.
    /// E.g., "cash management" → "CASH_MANAGEMENT", "food-and-drink" → "FOOD_AND_DRINK"
    /// </summary>
    private static string NormalizePlaidCode(string input)
    {
        return input.Trim().Replace('-', '_').Replace(' ', '_').ToUpperInvariant();
    }
}
