using FluentAssertions;
using NUnit.Framework;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Transactions;
using SmartFinances.Web.Pages.Finances.Subscriptions.Models;

namespace SmartFinances.Web.Tests.Pages;

[TestFixture]
public class EligibleStreamsTests
{
    private static RecurringTransaction Tx(
        int id,
        decimal amount,
        RecurringFrequency frequency,
        RecurringStreamStatus status = RecurringStreamStatus.Mature,
        string? merchant = "Merchant",
        string description = "Desc") => new()
    {
        Id = id,
        AverageAmount = amount,
        Frequency = frequency,
        Status = status,
        MerchantName = merchant,
        Description = description
    };

    [TestCase(RecurringFrequency.Weekly, 12.0, 52.0)]
    [TestCase(RecurringFrequency.Biweekly, 12.0, 26.0)]
    [TestCase(RecurringFrequency.SemiMonthly, 10.0, 20.0)]
    [TestCase(RecurringFrequency.Monthly, 10.0, 10.0)]
    [TestCase(RecurringFrequency.Annually, 120.0, 10.0)]
    public void ToMonthly_ConvertsEachFrequency(RecurringFrequency frequency, double amount, double expected)
    {
        EligibleStreams.ToMonthly(frequency, (decimal)amount).Should().Be((decimal)expected);
    }

    [Test]
    public void ToMonthly_Unknown_ReturnsNull()
    {
        EligibleStreams.ToMonthly(RecurringFrequency.Unknown, 10m).Should().BeNull();
    }

    [Test]
    public void From_NullOrEmpty_ReturnsEmptySet()
    {
        EligibleStreams.From(null).Streams.Should().BeEmpty();
        var empty = EligibleStreams.From([]);
        empty.Streams.Should().BeEmpty();
        empty.ExcludedCount.Should().Be(0);
    }

    [Test]
    public void From_IgnoresInflowsAndTombstoned_ExcludesUnknownFrequency()
    {
        var list = new[]
        {
            Tx(1, 10m, RecurringFrequency.Monthly),
            Tx(2, 120m, RecurringFrequency.Annually),
            Tx(3, -500m, RecurringFrequency.Monthly),                                  // inflow
            Tx(4, 99m, RecurringFrequency.Monthly, RecurringStreamStatus.Tombstoned),  // stopped
            Tx(5, 7m, RecurringFrequency.Unknown)                                      // excluded, counted
        };

        var set = EligibleStreams.From(list);

        set.Streams.Select(s => s.Id).Should().BeEquivalentTo([1, 2]);
        set.ExcludedCount.Should().Be(1);
        set.Streams.Sum(s => s.Monthly).Should().Be(20m);
    }

    [Test]
    public void From_Name_FallsBackToDescription_WhenMerchantMissing()
    {
        var set = EligibleStreams.From([Tx(1, 10m, RecurringFrequency.Monthly, merchant: " ", description: "Raw desc")]);

        set.Streams.Single().Name.Should().Be("Raw desc");
    }
}
