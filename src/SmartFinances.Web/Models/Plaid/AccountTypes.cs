// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

namespace SmartFinances.Web.Models.Plaid;

public enum NetClassification
{
    Unknown = 0,
    Asset,
    Liability
}

public enum AccountType
{
    Unknown = 0,
    Depository,
    Credit,
    Loan,
    Investment,
    Payroll,
    Other
}

public enum AccountSubtype
{
    Unknown = 0,

    // depository
    DepositoryCashManagement,
    DepositoryCD,
    DepositoryChecking,
    DepositoryEBT,
    DepositoryHSA,
    DepositoryMoneyMarket,
    DepositoryPayPal,
    DepositoryPrepaid,
    DepositorySavings,

    // credit
    CreditCreditCard,
    CreditPayPal,

    // loan
    LoanAuto,
    LoanBusiness,
    LoanCommercial,
    LoanConstruction,
    LoanConsumer,
    LoanHomeEquity,
    LoanLineOfCredit,
    LoanLoan,
    LoanMortgage,
    LoanOther,
    LoanOverdraft,
    LoanStudent,

    // investment
    InvestmentPlan529,
    InvestmentPlan401a,
    InvestmentPlan401k,
    InvestmentPlan403b,
    InvestmentPlan457b,
    InvestmentBrokerage,
    InvestmentCashISA,
    InvestmentCryptoExchange,
    InvestmentEducationSavingsAccount,
    InvestmentFixedAnnuity,
    InvestmentGIC,
    InvestmentHealthReimbursementArrangement,
    InvestmentHSA,
    InvestmentIRA,
    InvestmentISA,
    InvestmentKeogh,
    InvestmentLIF,
    InvestmentLifeInsurance,
    InvestmentLIRA,
    InvestmentLRIF,
    InvestmentLRSP,
    InvestmentMutualFund,
    InvestmentNonCustodialWallet,
    InvestmentNonTaxableBrokerageAccount,
    InvestmentOther,
    InvestmentOtherAnnuity,
    InvestmentOtherInsurance,
    InvestmentPension,
    InvestmentPRIF,
    InvestmentProfitSharingPlan,
    InvestmentQSHR,
    InvestmentRDSP,
    InvestmentRESP,
    InvestmentRetirement,
    InvestmentRLIF,
    InvestmentRoth,
    InvestmentRoth401k,
    InvestmentRRIF,
    InvestmentRRSP,
    InvestmentSARSEP,
    InvestmentSEPIRA,
    InvestmentSimpleIRA,
    InvestmentSIPP,
    InvestmentStockPlan,
    InvestmentTFSA,
    InvestmentThriftSavingsPlan,
    InvestmentTrust,
    InvestmentUGMA,
    InvestmentUTMA,
    InvestmentVariableAnnuity,

    // payroll
    PayrollPayroll,

    // other
    OtherOther
}

public static class AccountTypeUtils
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
        => TryParseAccountSubtype(AccountType.Unknown, value, out result);

    public static bool TryParseAccountSubtype(AccountType accountType, string? value, out AccountSubtype result)
    {
        result = AccountSubtype.Unknown;
        if (string.IsNullOrWhiteSpace(value)) return false;

        // Some Plaid subtype strings are ambiguous and require the parent account type.
        // When accountType is Unknown, we fall back to depository/other defaults.
        var normalized = value.Trim().ToLowerInvariant();

        result = normalized switch
        {
            // depository
            "cash management"               => AccountSubtype.DepositoryCashManagement,
            "cd"                            => AccountSubtype.DepositoryCD,
            "checking"                      => AccountSubtype.DepositoryChecking,
            "ebt"                           => AccountSubtype.DepositoryEBT,
            "hsa"                           => accountType == AccountType.Investment ? AccountSubtype.InvestmentHSA : AccountSubtype.DepositoryHSA,
            "money market"                  => AccountSubtype.DepositoryMoneyMarket,
            "paypal"                        => accountType == AccountType.Credit ? AccountSubtype.CreditPayPal : AccountSubtype.DepositoryPayPal,
            "prepaid"                       => AccountSubtype.DepositoryPrepaid,
            "savings"                       => AccountSubtype.DepositorySavings,
            // credit
            "credit card"                   => AccountSubtype.CreditCreditCard,
            // loan
            "auto"                          => AccountSubtype.LoanAuto,
            "business"                      => AccountSubtype.LoanBusiness,
            "commercial"                    => AccountSubtype.LoanCommercial,
            "construction"                  => AccountSubtype.LoanConstruction,
            "consumer"                      => AccountSubtype.LoanConsumer,
            "home equity"                   => AccountSubtype.LoanHomeEquity,
            "line of credit"                => AccountSubtype.LoanLineOfCredit,
            "loan"                          => AccountSubtype.LoanLoan,
            "mortgage"                      => AccountSubtype.LoanMortgage,
            "overdraft"                     => AccountSubtype.LoanOverdraft,
            "student"                       => AccountSubtype.LoanStudent,
            // investment
            "529"                           => AccountSubtype.InvestmentPlan529,
            "401a"                          => AccountSubtype.InvestmentPlan401a,
            "401k"                          => AccountSubtype.InvestmentPlan401k,
            "403b"                          => AccountSubtype.InvestmentPlan403b,
            "457b"                          => AccountSubtype.InvestmentPlan457b,
            "brokerage"                     => AccountSubtype.InvestmentBrokerage,
            "cash isa"                      => AccountSubtype.InvestmentCashISA,
            "crypto exchange"               => AccountSubtype.InvestmentCryptoExchange,
            "education savings account"     => AccountSubtype.InvestmentEducationSavingsAccount,
            "fixed annuity"                 => AccountSubtype.InvestmentFixedAnnuity,
            "gic"                           => AccountSubtype.InvestmentGIC,
            "health reimbursement arrangement" => AccountSubtype.InvestmentHealthReimbursementArrangement,
            "ira"                           => AccountSubtype.InvestmentIRA,
            "isa"                           => AccountSubtype.InvestmentISA,
            "keogh"                         => AccountSubtype.InvestmentKeogh,
            "lif"                           => AccountSubtype.InvestmentLIF,
            "life insurance"                => AccountSubtype.InvestmentLifeInsurance,
            "lira"                          => AccountSubtype.InvestmentLIRA,
            "lrif"                          => AccountSubtype.InvestmentLRIF,
            "lrsp"                          => AccountSubtype.InvestmentLRSP,
            "mutual fund"                   => AccountSubtype.InvestmentMutualFund,
            "non-custodial wallet"          => AccountSubtype.InvestmentNonCustodialWallet,
            "non-taxable brokerage account" => AccountSubtype.InvestmentNonTaxableBrokerageAccount,
            "other annuity"                 => AccountSubtype.InvestmentOtherAnnuity,
            "other insurance"               => AccountSubtype.InvestmentOtherInsurance,
            "pension"                       => AccountSubtype.InvestmentPension,
            "prif"                          => AccountSubtype.InvestmentPRIF,
            "profit sharing plan"           => AccountSubtype.InvestmentProfitSharingPlan,
            "qshr"                          => AccountSubtype.InvestmentQSHR,
            "rdsp"                          => AccountSubtype.InvestmentRDSP,
            "resp"                          => AccountSubtype.InvestmentRESP,
            "retirement"                    => AccountSubtype.InvestmentRetirement,
            "rlif"                          => AccountSubtype.InvestmentRLIF,
            "roth"                          => AccountSubtype.InvestmentRoth,
            "roth 401k"                     => AccountSubtype.InvestmentRoth401k,
            "rrif"                          => AccountSubtype.InvestmentRRIF,
            "rrsp"                          => AccountSubtype.InvestmentRRSP,
            "sarsep"                        => AccountSubtype.InvestmentSARSEP,
            "sep ira"                       => AccountSubtype.InvestmentSEPIRA,
            "simple ira"                    => AccountSubtype.InvestmentSimpleIRA,
            "sipp"                          => AccountSubtype.InvestmentSIPP,
            "stock plan"                    => AccountSubtype.InvestmentStockPlan,
            "tfsa"                          => AccountSubtype.InvestmentTFSA,
            "thrift savings plan"           => AccountSubtype.InvestmentThriftSavingsPlan,
            "trust"                         => AccountSubtype.InvestmentTrust,
            "ugma"                          => AccountSubtype.InvestmentUGMA,
            "utma"                          => AccountSubtype.InvestmentUTMA,
            "variable annuity"              => AccountSubtype.InvestmentVariableAnnuity,
            // payroll
            "payroll"                       => AccountSubtype.PayrollPayroll,
            // other
            "other"                         => accountType switch
            {
                AccountType.Loan => AccountSubtype.LoanOther,
                AccountType.Investment => AccountSubtype.InvestmentOther,
                _ => AccountSubtype.OtherOther
            },
            _                               => AccountSubtype.Unknown
        };

        return result != AccountSubtype.Unknown;
    }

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

    public static string ToDisplayString(this AccountSubtype subtype) => subtype switch
    {
        // depository
        AccountSubtype.DepositoryCashManagement             => "Cash Management",
        AccountSubtype.DepositoryCD                         => "CD",
        AccountSubtype.DepositoryChecking                   => "Checking",
        AccountSubtype.DepositoryEBT                        => "EBT",
        AccountSubtype.DepositoryHSA                        => "HSA",
        AccountSubtype.DepositoryMoneyMarket                => "Money Market",
        AccountSubtype.DepositoryPayPal                     => "PayPal",
        AccountSubtype.DepositoryPrepaid                    => "Prepaid",
        AccountSubtype.DepositorySavings                    => "Savings",
        // credit
        AccountSubtype.CreditCreditCard                     => "Credit Card",
        AccountSubtype.CreditPayPal                         => "PayPal",
        // loan
        AccountSubtype.LoanAuto                             => "Auto",
        AccountSubtype.LoanBusiness                         => "Business",
        AccountSubtype.LoanCommercial                       => "Commercial",
        AccountSubtype.LoanConstruction                     => "Construction",
        AccountSubtype.LoanConsumer                         => "Consumer",
        AccountSubtype.LoanHomeEquity                       => "Home Equity",
        AccountSubtype.LoanLineOfCredit                     => "Line of Credit",
        AccountSubtype.LoanLoan                             => "Loan",
        AccountSubtype.LoanMortgage                         => "Mortgage",
        AccountSubtype.LoanOther                            => "Other",
        AccountSubtype.LoanOverdraft                        => "Overdraft",
        AccountSubtype.LoanStudent                          => "Student",
        // investment
        AccountSubtype.InvestmentPlan529                    => "529",
        AccountSubtype.InvestmentPlan401a                   => "401a",
        AccountSubtype.InvestmentPlan401k                   => "401k",
        AccountSubtype.InvestmentPlan403b                   => "403B",
        AccountSubtype.InvestmentPlan457b                   => "457b",
        AccountSubtype.InvestmentBrokerage                  => "Brokerage",
        AccountSubtype.InvestmentCashISA                    => "Cash ISA",
        AccountSubtype.InvestmentCryptoExchange             => "Crypto Exchange",
        AccountSubtype.InvestmentEducationSavingsAccount    => "Education Savings Account",
        AccountSubtype.InvestmentFixedAnnuity               => "Fixed Annuity",
        AccountSubtype.InvestmentGIC                        => "GIC",
        AccountSubtype.InvestmentHealthReimbursementArrangement => "Health Reimbursement Arrangement",
        AccountSubtype.InvestmentHSA                        => "HSA",
        AccountSubtype.InvestmentIRA                        => "IRA",
        AccountSubtype.InvestmentISA                        => "ISA",
        AccountSubtype.InvestmentKeogh                      => "Keogh",
        AccountSubtype.InvestmentLIF                        => "LIF",
        AccountSubtype.InvestmentLifeInsurance              => "Life Insurance",
        AccountSubtype.InvestmentLIRA                       => "LIRA",
        AccountSubtype.InvestmentLRIF                       => "LRIF",
        AccountSubtype.InvestmentLRSP                       => "LRSP",
        AccountSubtype.InvestmentMutualFund                 => "Mutual Fund",
        AccountSubtype.InvestmentNonCustodialWallet         => "Non-Custodial Wallet",
        AccountSubtype.InvestmentNonTaxableBrokerageAccount => "Non-Taxable Brokerage Account",
        AccountSubtype.InvestmentOther                      => "Other",
        AccountSubtype.InvestmentOtherAnnuity               => "Other Annuity",
        AccountSubtype.InvestmentOtherInsurance             => "Other Insurance",
        AccountSubtype.InvestmentPension                    => "Pension",
        AccountSubtype.InvestmentPRIF                       => "PRIF",
        AccountSubtype.InvestmentProfitSharingPlan          => "Profit Sharing Plan",
        AccountSubtype.InvestmentQSHR                       => "QSHR",
        AccountSubtype.InvestmentRDSP                       => "RDSP",
        AccountSubtype.InvestmentRESP                       => "RESP",
        AccountSubtype.InvestmentRetirement                 => "Retirement",
        AccountSubtype.InvestmentRLIF                       => "RLIF",
        AccountSubtype.InvestmentRoth                       => "Roth",
        AccountSubtype.InvestmentRoth401k                   => "Roth 401k",
        AccountSubtype.InvestmentRRIF                       => "RRIF",
        AccountSubtype.InvestmentRRSP                       => "RRSP",
        AccountSubtype.InvestmentSARSEP                     => "SARSEP",
        AccountSubtype.InvestmentSEPIRA                     => "SEP IRA",
        AccountSubtype.InvestmentSimpleIRA                  => "Simple IRA",
        AccountSubtype.InvestmentSIPP                       => "SIPP",
        AccountSubtype.InvestmentStockPlan                  => "Stock Plan",
        AccountSubtype.InvestmentTFSA                       => "TFSA",
        AccountSubtype.InvestmentThriftSavingsPlan          => "Thrift Savings Plan",
        AccountSubtype.InvestmentTrust                      => "Trust",
        AccountSubtype.InvestmentUGMA                       => "UGMA",
        AccountSubtype.InvestmentUTMA                       => "UTMA",
        AccountSubtype.InvestmentVariableAnnuity            => "Variable Annuity",
        // payroll
        AccountSubtype.PayrollPayroll                       => "Payroll",
        // other
        AccountSubtype.OtherOther                           => "Other",
        _                                                   => "Unknown"
    };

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

