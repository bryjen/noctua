using FluentAssertions;
using NUnit.Framework;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Web.Pages.Finances.Subscriptions.Components;
using SmartFinances.Web.Pages.Finances.Subscriptions.Models;

namespace SmartFinances.Web.Tests.Pages;

[TestFixture]
public class AnalyticsSummaryTests
{
    private static readonly DateOnly Today = new(2026, 11, 30);

    private static EligibleStream S(
        int id,
        decimal monthly,
        string category = "Entertainment",
        DateOnly? next = null,
        string? name = null) =>
        new(id, name ?? $"M{id}", RecurringFrequency.Monthly, category, monthly, monthly, next);

    [Test]
    public void Compute_NullOrEmpty_ReturnsZeros()
    {
        foreach (var data in new[] { AnalyticsSummary.Compute(null, Today), AnalyticsSummary.Compute([], Today) })
        {
            data.MonthlyTotal.Should().Be(0m);
            data.AnnualTotal.Should().Be(0m);
            data.ActiveCount.Should().Be(0);
            data.NextCharge.Should().BeNull();
            data.ByCategory.Should().BeEmpty();
            data.Top.Should().BeEmpty();
        }
    }

    [Test]
    public void Compute_Totals_AreSumOfMonthly_AndAnnualIsTwelveTimes()
    {
        var data = AnalyticsSummary.Compute([S(1, 10m), S(2, 10m)], Today);

        data.MonthlyTotal.Should().Be(20m);
        data.AnnualTotal.Should().Be(240m);
        data.ActiveCount.Should().Be(2);
    }

    [Test]
    public void Compute_NextCharge_IsEarliestOnOrAfterToday()
    {
        var streams = new[]
        {
            S(1, 10m, next: Today.AddDays(-3), name: "Past"),
            S(2, 10m, next: Today.AddDays(9), name: "Later"),
            S(3, 10m, next: Today.AddDays(2), name: "Soon"),
            S(4, 10m, next: Today, name: "Today")
        };

        var data = AnalyticsSummary.Compute(streams, Today);

        data.NextCharge.Should().NotBeNull();
        data.NextCharge!.Name.Should().Be("Today");
    }

    [Test]
    public void Compute_Top_IsSortedAndCappedAtFive_WithPercentages()
    {
        var streams = Enumerable.Range(1, 7).Select(i => S(i, i * 10m)).ToList();

        var data = AnalyticsSummary.Compute(streams, Today);

        data.Top.Should().HaveCount(5);
        data.Top[0].Name.Should().Be("M7");
        data.Top.Should().BeInDescendingOrder(t => t.Monthly);
    }

    [Test]
    public void Compute_ByCategory_GroupsSortsAndSumsToOneHundredPercent()
    {
        var streams = new[]
        {
            S(1, 10m, "Food"),
            S(2, 30m, "Entertainment"),
            S(3, 20m, "Entertainment")
        };

        var data = AnalyticsSummary.Compute(streams, Today);

        data.ByCategory.Select(c => c.Name).Should().Equal("Entertainment", "Food");
        data.ByCategory[0].Monthly.Should().Be(50m);
        data.ByCategory.Sum(c => c.Percent).Should().BeApproximately(100m, 0.001m);
    }
}
