// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

namespace SmartFinances.Web.Models.Plaid;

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

/// <summary>
/// Detailed Plaid categories combining primary and subcategory.
/// Enum names intentionally mirror Plaid category strings.
/// </summary>
public enum PlaidDetailedCategory
{
    Unknown = 0,

    /// <summary>Dividends from investment accounts.</summary>
    INCOME_DIVIDENDS,
    /// <summary>Income from interest on savings accounts.</summary>
    INCOME_INTEREST_EARNED,
    /// <summary>Income from pension payments.</summary>
    INCOME_RETIREMENT_PENSION,
    /// <summary>Income from tax refunds.</summary>
    INCOME_TAX_REFUND,
    /// <summary>Income from unemployment benefits, including unemployment insurance and healthcare.</summary>
    INCOME_UNEMPLOYMENT,
    /// <summary>Income from salaries, gig-economy work, and tips earned.</summary>
    INCOME_WAGES,
    /// <summary>Other miscellaneous income, including alimony, social security, child support, and rental.</summary>
    INCOME_OTHER_INCOME,

    /// <summary>Loans and cash advances deposited into a bank account.</summary>
    TRANSFER_IN_CASH_ADVANCES_AND_LOANS,
    /// <summary>Cash, checks, and ATM deposits into a bank account.</summary>
    TRANSFER_IN_DEPOSIT,
    /// <summary>Inbound transfers to an investment or retirement account.</summary>
    TRANSFER_IN_INVESTMENT_AND_RETIREMENT_FUNDS,
    /// <summary>Inbound transfers to a savings account.</summary>
    TRANSFER_IN_SAVINGS,
    /// <summary>General inbound transfers from another account.</summary>
    TRANSFER_IN_ACCOUNT_TRANSFER,
    /// <summary>Other miscellaneous inbound transactions.</summary>
    TRANSFER_IN_OTHER_TRANSFER_IN,

    /// <summary>Transfers to an investment or retirement account, including investment apps such as Acorns and Betterment.</summary>
    TRANSFER_OUT_INVESTMENT_AND_RETIREMENT_FUNDS,
    /// <summary>Outbound transfers to savings accounts.</summary>
    TRANSFER_OUT_SAVINGS,
    /// <summary>Withdrawals from a bank account.</summary>
    TRANSFER_OUT_WITHDRAWAL,
    /// <summary>General outbound transfers to another account.</summary>
    TRANSFER_OUT_ACCOUNT_TRANSFER,
    /// <summary>Other miscellaneous outbound transactions.</summary>
    TRANSFER_OUT_OTHER_TRANSFER_OUT,

    /// <summary>Car loans and leases.</summary>
    LOAN_PAYMENTS_CAR_PAYMENT,
    /// <summary>Payments to a credit card; positive amounts for credit card subtypes and negative for depository subtypes.</summary>
    LOAN_PAYMENTS_CREDIT_CARD_PAYMENT,
    /// <summary>Personal loans, including cash advances and buy now pay later repayments.</summary>
    LOAN_PAYMENTS_PERSONAL_LOAN_PAYMENT,
    /// <summary>Payments on mortgages.</summary>
    LOAN_PAYMENTS_MORTGAGE_PAYMENT,
    /// <summary>Payments on student loans.</summary>
    LOAN_PAYMENTS_STUDENT_LOAN_PAYMENT,
    /// <summary>Other miscellaneous debt payments.</summary>
    LOAN_PAYMENTS_OTHER_PAYMENT,

    /// <summary>Fees incurred for out-of-network ATMs.</summary>
    BANK_FEES_ATM_FEES,
    /// <summary>Fees incurred on non-domestic transactions.</summary>
    BANK_FEES_FOREIGN_TRANSACTION_FEES,
    /// <summary>Fees relating to insufficient funds.</summary>
    BANK_FEES_INSUFFICIENT_FUNDS,
    /// <summary>Fees incurred for interest on purchases, including not-paid-in-full or interest on cash advances.</summary>
    BANK_FEES_INTEREST_CHARGE,
    /// <summary>Fees incurred when an account is in overdraft.</summary>
    BANK_FEES_OVERDRAFT_FEES,
    /// <summary>Other miscellaneous bank fees.</summary>
    BANK_FEES_OTHER_BANK_FEES,

    /// <summary>Gambling, casinos, and sports betting.</summary>
    ENTERTAINMENT_CASINOS_AND_GAMBLING,
    /// <summary>Digital and in-person music purchases, including music streaming services.</summary>
    ENTERTAINMENT_MUSIC_AND_AUDIO,
    /// <summary>Purchases made at sporting events, music venues, concerts, museums, and amusement parks.</summary>
    ENTERTAINMENT_SPORTING_EVENTS_AMUSEMENT_PARKS_AND_MUSEUMS,
    /// <summary>In home movie streaming services and movie theaters.</summary>
    ENTERTAINMENT_TV_AND_MOVIES,
    /// <summary>Digital and in-person video game purchases.</summary>
    ENTERTAINMENT_VIDEO_GAMES,
    /// <summary>Other miscellaneous entertainment purchases, including night life and adult entertainment.</summary>
    ENTERTAINMENT_OTHER_ENTERTAINMENT,

    /// <summary>Beer, wine, and liquor stores.</summary>
    FOOD_AND_DRINK_BEER_WINE_AND_LIQUOR,
    /// <summary>Purchases at coffee shops or cafes.</summary>
    FOOD_AND_DRINK_COFFEE,
    /// <summary>Dining expenses for fast food chains.</summary>
    FOOD_AND_DRINK_FAST_FOOD,
    /// <summary>Purchases for fresh produce and groceries, including farmers' markets.</summary>
    FOOD_AND_DRINK_GROCERIES,
    /// <summary>Dining expenses for restaurants, bars, gastropubs, and diners.</summary>
    FOOD_AND_DRINK_RESTAURANT,
    /// <summary>Purchases made at vending machine operators.</summary>
    FOOD_AND_DRINK_VENDING_MACHINES,
    /// <summary>Other miscellaneous food and drink, including desserts, juice bars, and delis.</summary>
    FOOD_AND_DRINK_OTHER_FOOD_AND_DRINK,

    /// <summary>Books, magazines, and news.</summary>
    GENERAL_MERCHANDISE_BOOKSTORES_AND_NEWSSTANDS,
    /// <summary>Apparel, shoes, and jewelry.</summary>
    GENERAL_MERCHANDISE_CLOTHING_AND_ACCESSORIES,
    /// <summary>Purchases at convenience stores.</summary>
    GENERAL_MERCHANDISE_CONVENIENCE_STORES,
    /// <summary>Retail stores with wide ranges of consumer goods, typically specializing in clothing and home goods.</summary>
    GENERAL_MERCHANDISE_DEPARTMENT_STORES,
    /// <summary>Stores selling goods at a discounted price.</summary>
    GENERAL_MERCHANDISE_DISCOUNT_STORES,
    /// <summary>Electronics stores and websites.</summary>
    GENERAL_MERCHANDISE_ELECTRONICS,
    /// <summary>Photo, gifts, cards, and floral stores.</summary>
    GENERAL_MERCHANDISE_GIFTS_AND_NOVELTIES,
    /// <summary>Stores that specialize in office goods.</summary>
    GENERAL_MERCHANDISE_OFFICE_SUPPLIES,
    /// <summary>Multi-purpose e-commerce platforms such as Etsy, Ebay, and Amazon.</summary>
    GENERAL_MERCHANDISE_ONLINE_MARKETPLACES,
    /// <summary>Pet supplies and pet food.</summary>
    GENERAL_MERCHANDISE_PET_SUPPLIES,
    /// <summary>Sporting goods, camping gear, and outdoor equipment.</summary>
    GENERAL_MERCHANDISE_SPORTING_GOODS,
    /// <summary>Superstores such as Target and Walmart, selling both groceries and general merchandise.</summary>
    GENERAL_MERCHANDISE_SUPERSTORES,
    /// <summary>Purchases for tobacco and vaping products.</summary>
    GENERAL_MERCHANDISE_TOBACCO_AND_VAPE,
    /// <summary>Other miscellaneous merchandise, including toys, hobbies, and arts and crafts.</summary>
    GENERAL_MERCHANDISE_OTHER_GENERAL_MERCHANDISE,

    /// <summary>Furniture, bedding, and home accessories.</summary>
    HOME_IMPROVEMENT_FURNITURE,
    /// <summary>Building materials, hardware stores, paint, and wallpaper.</summary>
    HOME_IMPROVEMENT_HARDWARE,
    /// <summary>Plumbing, lighting, gardening, and roofing.</summary>
    HOME_IMPROVEMENT_REPAIR_AND_MAINTENANCE,
    /// <summary>Home security system purchases.</summary>
    HOME_IMPROVEMENT_SECURITY,
    /// <summary>Other miscellaneous home purchases, including pool installation and pest control.</summary>
    HOME_IMPROVEMENT_OTHER_HOME_IMPROVEMENT,

    /// <summary>Dentists and general dental care.</summary>
    MEDICAL_DENTAL_CARE,
    /// <summary>Optometrists, contacts, and glasses stores.</summary>
    MEDICAL_EYE_CARE,
    /// <summary>Nursing care and facilities.</summary>
    MEDICAL_NURSING_CARE,
    /// <summary>Pharmacies and nutrition shops.</summary>
    MEDICAL_PHARMACIES_AND_SUPPLEMENTS,
    /// <summary>Doctors and physicians.</summary>
    MEDICAL_PRIMARY_CARE,
    /// <summary>Prevention and care procedures for animals.</summary>
    MEDICAL_VETERINARY_SERVICES,
    /// <summary>Other miscellaneous medical, including blood work, hospitals, and ambulances.</summary>
    MEDICAL_OTHER_MEDICAL,

    /// <summary>Gyms, fitness centers, and workout classes.</summary>
    PERSONAL_CARE_GYMS_AND_FITNESS_CENTERS,
    /// <summary>Manicures, haircuts, waxing, spa/massages, and bath and beauty products.</summary>
    PERSONAL_CARE_HAIR_AND_BEAUTY,
    /// <summary>Wash and fold, and dry cleaning expenses.</summary>
    PERSONAL_CARE_LAUNDRY_AND_DRY_CLEANING,
    /// <summary>Other miscellaneous personal care, including mental health apps and services.</summary>
    PERSONAL_CARE_OTHER_PERSONAL_CARE,

    /// <summary>Financial planning, tax, and accounting services.</summary>
    GENERAL_SERVICES_ACCOUNTING_AND_FINANCIAL_PLANNING,
    /// <summary>Oil changes, car washes, repairs, and towing.</summary>
    GENERAL_SERVICES_AUTOMOTIVE,
    /// <summary>Babysitters and daycare.</summary>
    GENERAL_SERVICES_CHILDCARE,
    /// <summary>Consulting and legal services.</summary>
    GENERAL_SERVICES_CONSULTING_AND_LEGAL,
    /// <summary>Elementary, high school, professional schools, and college tuition.</summary>
    GENERAL_SERVICES_EDUCATION,
    /// <summary>Insurance for auto, home, and healthcare.</summary>
    GENERAL_SERVICES_INSURANCE,
    /// <summary>Mail, packaging, and shipping services.</summary>
    GENERAL_SERVICES_POSTAGE_AND_SHIPPING,
    /// <summary>Storage services and facilities.</summary>
    GENERAL_SERVICES_STORAGE,
    /// <summary>Other miscellaneous services, including advertising and cloud storage.</summary>
    GENERAL_SERVICES_OTHER_GENERAL_SERVICES,

    /// <summary>Charitable, political, and religious donations.</summary>
    GOVERNMENT_AND_NON_PROFIT_DONATIONS,
    /// <summary>Government departments and agencies, such as driving licences and passport renewal.</summary>
    GOVERNMENT_AND_NON_PROFIT_GOVERNMENT_DEPARTMENTS_AND_AGENCIES,
    /// <summary>Tax payments, including income and property taxes.</summary>
    GOVERNMENT_AND_NON_PROFIT_TAX_PAYMENT,
    /// <summary>Other miscellaneous government and non-profit agencies.</summary>
    GOVERNMENT_AND_NON_PROFIT_OTHER_GOVERNMENT_AND_NON_PROFIT,

    /// <summary>Bike and scooter rentals.</summary>
    TRANSPORTATION_BIKES_AND_SCOOTERS,
    /// <summary>Purchases at a gas station.</summary>
    TRANSPORTATION_GAS,
    /// <summary>Parking fees and expenses.</summary>
    TRANSPORTATION_PARKING,
    /// <summary>Public transportation, including rail and train, buses, and metro.</summary>
    TRANSPORTATION_PUBLIC_TRANSIT,
    /// <summary>Taxi and ride share services.</summary>
    TRANSPORTATION_TAXIS_AND_RIDE_SHARES,
    /// <summary>Toll expenses.</summary>
    TRANSPORTATION_TOLLS,
    /// <summary>Other miscellaneous transportation expenses.</summary>
    TRANSPORTATION_OTHER_TRANSPORTATION,

    /// <summary>Airline expenses.</summary>
    TRAVEL_FLIGHTS,
    /// <summary>Hotels, motels, and hosted accommodation such as Airbnb.</summary>
    TRAVEL_LODGING,
    /// <summary>Rental cars, charter buses, and trucks.</summary>
    TRAVEL_RENTAL_CARS,
    /// <summary>Other miscellaneous travel expenses.</summary>
    TRAVEL_OTHER_TRAVEL,

    /// <summary>Gas and electricity bills.</summary>
    RENT_AND_UTILITIES_GAS_AND_ELECTRICITY,
    /// <summary>Internet and cable bills.</summary>
    RENT_AND_UTILITIES_INTERNET_AND_CABLE,
    /// <summary>Rent payment.</summary>
    RENT_AND_UTILITIES_RENT,
    /// <summary>Sewage and garbage disposal bills.</summary>
    RENT_AND_UTILITIES_SEWAGE_AND_WASTE_MANAGEMENT,
    /// <summary>Cell phone bills.</summary>
    RENT_AND_UTILITIES_TELEPHONE,
    /// <summary>Water bills.</summary>
    RENT_AND_UTILITIES_WATER,
    /// <summary>Other miscellaneous utility bills.</summary>
    RENT_AND_UTILITIES_OTHER_UTILITIES
}
