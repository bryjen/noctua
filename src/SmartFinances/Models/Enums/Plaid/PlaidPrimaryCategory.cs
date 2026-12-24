// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

namespace SmartFinances.Models.Enums.Plaid;

/// <summary>
/// High-level Plaid primary categories.
/// </summary>
public enum PlaidPrimaryCategory
{
    Unknown = 0,
    Income,
    TransferIn,
    TransferOut,
    LoanPayments,
    BankFees,
    Entertainment,
    FoodAndDrink,
    GeneralMerchandise,
    HomeImprovement,
    Medical,
    PersonalCare,
    GeneralServices,
    GovernmentAndNonProfit,
    Transportation,
    Travel,
    RentAndUtilities
}
