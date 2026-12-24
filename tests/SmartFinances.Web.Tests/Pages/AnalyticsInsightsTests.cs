using FluentAssertions;
using NUnit.Framework;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Web.Pages.Finances.Subscriptions.Components;
using SmartFinances.Web.Pages.Finances.Subscriptions.Models;

namespace SmartFinances.Web.Tests.Pages;

[TestFixture]
public class AnalyticsInsightsTests
{
    private static EligibleStream S(int id, string name, decimal monthly) =>
        new(id, name, RecurringFrequency.Monthly, "Entertainment", monthly, monthly, null);

    private static readonly IReadOnlyList<EligibleStream> Streams =
    [
        S(1, "Netflix", 15m),
        S(2, "Hulu", 10m),
        S(3, "Max", 16m),
        S(4, "Gym", 40m)
    ];

    private static InsightsResponse Response(
        PurposeGroup[]? groups = null,
        InsightItem[]? insights = null) =>
        new(groups?.ToList() ?? [], insights?.ToList() ?? []);

    [Test]
    public void PostProcess_SingletonGroups_AreKept_AndNotFlaggedAsOverlap()
    {
        var response = Response([new("Fitness", [4]), new("Video", [1])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups.Should().Contain(g => g.Label == "Fitness" && !g.IsOverlap);
        groups.Should().Contain(g => g.Label == "Video" && !g.IsOverlap);
    }

    [Test]
    public void PostProcess_TwoOrMoreMembers_FlagsOverlap_AndComputesTotalFromRealAmounts()
    {
        var response = Response([new("Video streaming", [1, 2, 3])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        var video = groups.Single(g => g.Label == "Video streaming");
        video.IsOverlap.Should().BeTrue();
        video.MonthlyTotal.Should().Be(41m);
    }

    [Test]
    public void PostProcess_DropsInventedIds()
    {
        var response = Response([new("Video", [1, 2, 999])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups.Single(g => g.Label == "Video").Names.Should().BeEquivalentTo(["Netflix", "Hulu"]);
    }

    [Test]
    public void PostProcess_StreamsTheModelSkipped_GoToOther_SoEveryStreamAppearsOnce()
    {
        var response = Response([new("Video", [1, 2])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups.SelectMany(g => g.Names).Should().BeEquivalentTo(["Netflix", "Hulu", "Max", "Gym"]);
        var other = groups.Single(g => g.Label == "Other");
        other.Names.Should().BeEquivalentTo(["Max", "Gym"]);
        other.IsOverlap.Should().BeFalse();
    }

    [Test]
    public void PostProcess_IdPlacedInTwoGroups_IsKeptInTheFirstOnly()
    {
        var response = Response([new("A", [1, 2]), new("B", [2, 3])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups.Single(g => g.Label == "A").Names.Should().BeEquivalentTo(["Netflix", "Hulu"]);
        groups.SelectMany(g => g.Names).Count(n => n == "Hulu").Should().Be(1);
    }

    [Test]
    public void PostProcess_SameLabelDifferentCase_IsMerged()
    {
        var response = Response([new("Video", [1]), new("video", [2])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups.Where(g => string.Equals(g.Label, "Video", StringComparison.OrdinalIgnoreCase))
            .Should().ContainSingle()
            .Which.Names.Should().HaveCount(2);
    }

    [Test]
    public void PostProcess_OtherGroup_IsOrderedLast()
    {
        var response = Response([new("Other", [4]), new("Video", [1, 2])]);

        var (groups, _) = ChatClientHelpers.PostProcess(response, Streams);

        groups[^1].Label.Should().Be("Other");
    }

    [Test]
    public void PostProcess_Insights_AreCapped_NormalizedAndResolvedToNames()
    {
        var items = new[]
        {
            new InsightItem("OVERLAP", "Two streaming services.", [1, 2, 999]),
            new InsightItem("weird", "Something else.", []),
            new InsightItem("review", "   ", [3]),   // empty text, dropped
            new InsightItem("positive", "Fine.", [4]),
            new InsightItem("info", "Four.", []),
            new InsightItem("info", "Five.", [])
        };

        var (_, insights) = ChatClientHelpers.PostProcess(Response(insights: items), Streams);

        insights.Should().HaveCount(4);
        insights[0].Kind.Should().Be("overlap");
        insights[0].Names.Should().BeEquivalentTo(["Netflix", "Hulu"]);
        insights[1].Kind.Should().Be("info");
        insights.Should().NotContain(i => string.IsNullOrWhiteSpace(i.Text));
    }

    [Test]
    public void PostProcess_NullResponseOrNoStreams_ReturnsEmpty()
    {
        ChatClientHelpers.PostProcess(null, Streams).Groups.Should().BeEmpty();
        ChatClientHelpers.PostProcess(Response([new("A", [1])]), []).Groups.Should().BeEmpty();
    }

    [Test]
    public void ExtractJson_StripsMarkdownFence()
    {
        var text = "```json\n{\"groups\":[]}\n```";

        AnalyticsInsights.ExtractJson(text).Should().Be("{\"groups\":[]}");
    }

    [Test]
    public void ExtractJson_SurroundingProse_IsIgnored()
    {
        var text = "Here you go:\n{\"groups\":[],\"insights\":[]}\nHope that helps.";

        AnalyticsInsights.ExtractJson(text).Should().Be("{\"groups\":[],\"insights\":[]}");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("no json here")]
    public void ExtractJson_NoObject_ReturnsNull(string? text)
    {
        AnalyticsInsights.ExtractJson(text).Should().BeNull();
    }
}
