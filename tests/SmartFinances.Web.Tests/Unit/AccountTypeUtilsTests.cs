using SmartFinances.Web.Models.Plaid;

namespace SmartFinances.Web.Tests.Unit;

public sealed class AccountTypeUtilsTests
{
    [Test]
    public void TryParseAccountSubtype_Paypal_ResolvesByAccountType()
    {
        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Credit, "paypal", out var credit), Is.True);
        Assert.That(credit, Is.EqualTo(AccountSubtype.CreditPayPal));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Depository, "paypal", out var depository), Is.True);
        Assert.That(depository, Is.EqualTo(AccountSubtype.DepositoryPayPal));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype("paypal", out var unknownType), Is.True);
        Assert.That(unknownType, Is.EqualTo(AccountSubtype.DepositoryPayPal));
    }

    [Test]
    public void TryParseAccountSubtype_Hsa_ResolvesByAccountType()
    {
        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Investment, "hsa", out var investment), Is.True);
        Assert.That(investment, Is.EqualTo(AccountSubtype.InvestmentHSA));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Depository, "hsa", out var depository), Is.True);
        Assert.That(depository, Is.EqualTo(AccountSubtype.DepositoryHSA));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype("hsa", out var unknownType), Is.True);
        Assert.That(unknownType, Is.EqualTo(AccountSubtype.DepositoryHSA));
    }

    [Test]
    public void TryParseAccountSubtype_Other_ResolvesByAccountType()
    {
        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Loan, "other", out var loan), Is.True);
        Assert.That(loan, Is.EqualTo(AccountSubtype.LoanOther));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Investment, "other", out var investment), Is.True);
        Assert.That(investment, Is.EqualTo(AccountSubtype.InvestmentOther));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype(AccountType.Other, "other", out var other), Is.True);
        Assert.That(other, Is.EqualTo(AccountSubtype.OtherOther));

        Assert.That(AccountTypeUtils.TryParseAccountSubtype("other", out var unknownType), Is.True);
        Assert.That(unknownType, Is.EqualTo(AccountSubtype.OtherOther));
    }
}
