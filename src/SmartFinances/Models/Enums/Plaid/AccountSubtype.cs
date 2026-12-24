// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

using SmartFinances.Attributes;

namespace SmartFinances.Models.Enums.Plaid;

public enum AccountSubtype
{
    Unknown = 0,

    // depository
    [AccountTypeMetadata("Cash Management", AccountType.Depository, "cash management")]
    DepositoryCashManagement,
    [AccountTypeMetadata("CD", AccountType.Depository, "cd")]
    DepositoryCD,
    [AccountTypeMetadata("Checking", AccountType.Depository, "checking")]
    DepositoryChecking,
    [AccountTypeMetadata("EBT", AccountType.Depository, "ebt")]
    DepositoryEBT,
    [AccountTypeMetadata("HSA", AccountType.Depository, "hsa")]
    DepositoryHSA,
    [AccountTypeMetadata("Money Market", AccountType.Depository, "money market")]
    DepositoryMoneyMarket,
    [AccountTypeMetadata("PayPal", AccountType.Depository, "paypal")]
    DepositoryPayPal,
    [AccountTypeMetadata("Prepaid", AccountType.Depository, "prepaid")]
    DepositoryPrepaid,
    [AccountTypeMetadata("Savings", AccountType.Depository, "savings")]
    DepositorySavings,

    // credit
    [AccountTypeMetadata("Credit Card", AccountType.Credit, "credit card")]
    CreditCreditCard,
    [AccountTypeMetadata("PayPal", AccountType.Credit, "paypal")]
    CreditPayPal,

    // loan
    [AccountTypeMetadata("Auto", AccountType.Loan, "auto")]
    LoanAuto,
    [AccountTypeMetadata("Business", AccountType.Loan, "business")]
    LoanBusiness,
    [AccountTypeMetadata("Commercial", AccountType.Loan, "commercial")]
    LoanCommercial,
    [AccountTypeMetadata("Construction", AccountType.Loan, "construction")]
    LoanConstruction,
    [AccountTypeMetadata("Consumer", AccountType.Loan, "consumer")]
    LoanConsumer,
    [AccountTypeMetadata("Home Equity", AccountType.Loan, "home equity")]
    LoanHomeEquity,
    [AccountTypeMetadata("Line of Credit", AccountType.Loan, "line of credit")]
    LoanLineOfCredit,
    [AccountTypeMetadata("Loan", AccountType.Loan, "loan")]
    LoanLoan,
    [AccountTypeMetadata("Mortgage", AccountType.Loan, "mortgage")]
    LoanMortgage,
    [AccountTypeMetadata("Other", AccountType.Loan, "other")]
    LoanOther,
    [AccountTypeMetadata("Overdraft", AccountType.Loan, "overdraft")]
    LoanOverdraft,
    [AccountTypeMetadata("Student", AccountType.Loan, "student")]
    LoanStudent,

    // investment
    [AccountTypeMetadata("529", AccountType.Investment, "529")]
    InvestmentPlan529,
    [AccountTypeMetadata("401a", AccountType.Investment, "401a")]
    InvestmentPlan401a,
    [AccountTypeMetadata("401k", AccountType.Investment, "401k")]
    InvestmentPlan401k,
    [AccountTypeMetadata("403B", AccountType.Investment, "403b")]
    InvestmentPlan403b,
    [AccountTypeMetadata("457b", AccountType.Investment, "457b")]
    InvestmentPlan457b,
    [AccountTypeMetadata("Brokerage", AccountType.Investment, "brokerage")]
    InvestmentBrokerage,
    [AccountTypeMetadata("Cash ISA", AccountType.Investment, "cash isa")]
    InvestmentCashISA,
    [AccountTypeMetadata("Crypto Exchange", AccountType.Investment, "crypto exchange")]
    InvestmentCryptoExchange,
    [AccountTypeMetadata("Education Savings Account", AccountType.Investment, "education savings account")]
    InvestmentEducationSavingsAccount,
    [AccountTypeMetadata("Fixed Annuity", AccountType.Investment, "fixed annuity")]
    InvestmentFixedAnnuity,
    [AccountTypeMetadata("GIC", AccountType.Investment, "gic")]
    InvestmentGIC,
    [AccountTypeMetadata("Health Reimbursement Arrangement", AccountType.Investment, "health reimbursement arrangement")]
    InvestmentHealthReimbursementArrangement,
    [AccountTypeMetadata("HSA", AccountType.Investment, "hsa")]
    InvestmentHSA,
    [AccountTypeMetadata("IRA", AccountType.Investment, "ira")]
    InvestmentIRA,
    [AccountTypeMetadata("ISA", AccountType.Investment, "isa")]
    InvestmentISA,
    [AccountTypeMetadata("Keogh", AccountType.Investment, "keogh")]
    InvestmentKeogh,
    [AccountTypeMetadata("LIF", AccountType.Investment, "lif")]
    InvestmentLIF,
    [AccountTypeMetadata("Life Insurance", AccountType.Investment, "life insurance")]
    InvestmentLifeInsurance,
    [AccountTypeMetadata("LIRA", AccountType.Investment, "lira")]
    InvestmentLIRA,
    [AccountTypeMetadata("LRIF", AccountType.Investment, "lrif")]
    InvestmentLRIF,
    [AccountTypeMetadata("LRSP", AccountType.Investment, "lrsp")]
    InvestmentLRSP,
    [AccountTypeMetadata("Mutual Fund", AccountType.Investment, "mutual fund")]
    InvestmentMutualFund,
    [AccountTypeMetadata("Non-Custodial Wallet", AccountType.Investment, "non-custodial wallet")]
    InvestmentNonCustodialWallet,
    [AccountTypeMetadata("Non-Taxable Brokerage Account", AccountType.Investment, "non-taxable brokerage account")]
    InvestmentNonTaxableBrokerageAccount,
    [AccountTypeMetadata("Other", AccountType.Investment, "other")]
    InvestmentOther,
    [AccountTypeMetadata("Other Annuity", AccountType.Investment, "other annuity")]
    InvestmentOtherAnnuity,
    [AccountTypeMetadata("Other Insurance", AccountType.Investment, "other insurance")]
    InvestmentOtherInsurance,
    [AccountTypeMetadata("Pension", AccountType.Investment, "pension")]
    InvestmentPension,
    [AccountTypeMetadata("PRIF", AccountType.Investment, "prif")]
    InvestmentPRIF,
    [AccountTypeMetadata("Profit Sharing Plan", AccountType.Investment, "profit sharing plan")]
    InvestmentProfitSharingPlan,
    [AccountTypeMetadata("QSHR", AccountType.Investment, "qshr")]
    InvestmentQSHR,
    [AccountTypeMetadata("RDSP", AccountType.Investment, "rdsp")]
    InvestmentRDSP,
    [AccountTypeMetadata("RESP", AccountType.Investment, "resp")]
    InvestmentRESP,
    [AccountTypeMetadata("Retirement", AccountType.Investment, "retirement")]
    InvestmentRetirement,
    [AccountTypeMetadata("RLIF", AccountType.Investment, "rlif")]
    InvestmentRLIF,
    [AccountTypeMetadata("Roth", AccountType.Investment, "roth")]
    InvestmentRoth,
    [AccountTypeMetadata("Roth 401k", AccountType.Investment, "roth 401k")]
    InvestmentRoth401k,
    [AccountTypeMetadata("RRIF", AccountType.Investment, "rrif")]
    InvestmentRRIF,
    [AccountTypeMetadata("RRSP", AccountType.Investment, "rrsp")]
    InvestmentRRSP,
    [AccountTypeMetadata("SARSEP", AccountType.Investment, "sarsep")]
    InvestmentSARSEP,
    [AccountTypeMetadata("SEP IRA", AccountType.Investment, "sep ira")]
    InvestmentSEPIRA,
    [AccountTypeMetadata("Simple IRA", AccountType.Investment, "simple ira")]
    InvestmentSimpleIRA,
    [AccountTypeMetadata("SIPP", AccountType.Investment, "sipp")]
    InvestmentSIPP,
    [AccountTypeMetadata("Stock Plan", AccountType.Investment, "stock plan")]
    InvestmentStockPlan,
    [AccountTypeMetadata("TFSA", AccountType.Investment, "tfsa")]
    InvestmentTFSA,
    [AccountTypeMetadata("Thrift Savings Plan", AccountType.Investment, "thrift savings plan")]
    InvestmentThriftSavingsPlan,
    [AccountTypeMetadata("Trust", AccountType.Investment, "trust")]
    InvestmentTrust,
    [AccountTypeMetadata("UGMA", AccountType.Investment, "ugma")]
    InvestmentUGMA,
    [AccountTypeMetadata("UTMA", AccountType.Investment, "utma")]
    InvestmentUTMA,
    [AccountTypeMetadata("Variable Annuity", AccountType.Investment, "variable annuity")]
    InvestmentVariableAnnuity,

    // payroll
    [AccountTypeMetadata("Payroll", AccountType.Payroll, "payroll")]
    PayrollPayroll,

    // other
    [AccountTypeMetadata("Other", AccountType.Other, "other")]
    OtherOther
}
