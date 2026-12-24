using FluentAssertions;
using NUnit.Framework;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Transactions.Enrichment;

namespace SmartFinances.Web.Tests.Services;

/// <summary>
/// Tests for <see cref="TransactionHashing"/>: the descriptor-key normalizer used as the enrichment cache key.
/// Descriptors are taken from the debug enrich page's sample transactions.
/// </summary>
[TestFixture]
public class TransactionHashingTests
{
    [TestCase("GRUBHUBCHICKFILA", "GRUBHUBCHICKFILA")]
    [TestCase("PURCHASE WM SUPERCENTER #1700", "PURCHASE WM SUPERCENTER")]
    [TestCase("COSTCO WHSE #0775", "COSTCO WHSE")]
    [TestCase("WAWA 915 MEDFORD NJ", "WAWA MEDFORD NJ")]
    [TestCase("DD DOORDASH BURGERKIN 855-123-4567 CA", "DD DOORDASH BURGERKIN CA")]
    [TestCase("AMAZON.COM*MJ3LO9AN2", "AMAZON.COM*")]
    [TestCase("SLACK T86KDKX0Y5", "SLACK")]
    public void Normalize_StripsNoise(string raw, string expected)
    {
        TransactionHashing.Normalize(raw).Should().Be(expected);
    }

    [TestCase("SQ *KHAO SOI")]
    [TestCase("TST *JETTIES BAGELS")]
    [TestCase("MTA*NYCT PAYGO")]
    [TestCase("XCEL ENERGY-WI RETRY PYMT")]
    [TestCase("HOME DEPOT")]
    public void Normalize_KeepsProcessorPrefixesAndMerchantWords(string raw)
    {
        TransactionHashing.Normalize(raw).Should().Be(raw);
    }

    [TestCase("7-ELEVEN 12345", "7-ELEVEN")]
    [TestCase("99 RANCH MARKET", "99 RANCH MARKET")]
    [TestCase("365 MARKET 4521", "365 MARKET")]
    public void Normalize_KeepsLeadingNumbersThatArePartOfTheName(string raw, string expected)
    {
        TransactionHashing.Normalize(raw).Should().Be(expected);
    }

    [TestCase("(855) 123 4567 ACME", "ACME")]
    [TestCase("ACME 855.123.4567", "ACME")]
    public void Normalize_StripsPhoneNumberFormats(string raw, string expected)
    {
        TransactionHashing.Normalize(raw).Should().Be(expected);
    }

    [Test]
    public void Normalize_SameMerchantDifferentStoreNumbers_ShareOneKey()
    {
        var a = TransactionHashing.Normalize("PURCHASE WM SUPERCENTER #1700");
        var b = TransactionHashing.Normalize("PURCHASE WM SUPERCENTER #1701");

        a.Should().Be(b);
    }

    [Test]
    public void Normalize_DifferentSquareMerchants_StayDistinct()
    {
        var a = TransactionHashing.Normalize("SQ *KHAO SOI");
        var b = TransactionHashing.Normalize("SQ *OTHER SHOP");

        a.Should().NotBe(b);
    }

    [Test]
    public void Normalize_IsCaseAndWhitespaceInsensitive()
    {
        TransactionHashing.Normalize("  Costco   Whse #0775 ").Should().Be("COSTCO WHSE");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Normalize_BlankInput_ReturnsEmpty(string? raw)
    {
        TransactionHashing.Normalize(raw).Should().BeEmpty();
    }

    [Test]
    public void Normalize_EverythingStripped_FallsBackToRawUppercase()
    {
        TransactionHashing.Normalize("#1234").Should().Be("#1234");
    }

    [Test]
    public void Normalize_OverlongInput_IsTruncatedToColumnLimit()
    {
        var raw = string.Join(' ', Enumerable.Repeat("LONGMERCHANT", 30));

        TransactionHashing.Normalize(raw).Length.Should().Be(128);
    }

    [Test]
    public void GetDescriptor_UsesTransactionDescription()
    {
        var tx = new Transaction { Description = "Costco Whse #0775" };

        tx.GetDescriptor().Should().Be("COSTCO WHSE");
    }

    [Test]
    public void NormalizerVersion_IsPositive()
    {
        TransactionHashing.NormalizerVersion.Should().BeGreaterThan(0);
    }
}
