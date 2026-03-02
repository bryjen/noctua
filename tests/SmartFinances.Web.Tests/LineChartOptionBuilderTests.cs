using SmartFinances.Web.Components.Charts.LineChart;

namespace SmartFinances.Web.Tests;

public class LineChartOptionBuilderTests
{
    private sealed record SamplePoint(string Month, decimal Sales, string? Optional = null);

    [Test]
    public void Build_ShouldCreateCategoryAxisAndSeriesData()
    {
        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
            new("Feb", 125.5m),
            new("Mar", 95m),
        };

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: true, Highlighted: false),
            ]);

        Assert.That(option.XAxis.Type, Is.EqualTo("category"));
        Assert.That(option.YAxis.Type, Is.EqualTo("value"));
        Assert.That(option.XAxis.Data, Is.EqualTo(new object?[] { "Jan", "Feb", "Mar" }));

        Assert.That(option.Series, Has.Count.EqualTo(1));
        Assert.That(option.Series[0].Data, Is.EqualTo(new double?[] { 100d, 125.5d, 95d }));
        Assert.That(option.Series[0].Smooth, Is.True);
        Assert.That(option.Series[0].LineStyle.Width, Is.EqualTo(2));
        Assert.That(option.Series[0].AreaStyle.Opacity, Is.EqualTo(0.15));
        Assert.That(option.Tooltip, Is.Null);
    }

    [Test]
    public void Build_ShouldAddTooltip_WhenEnabled()
    {
        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
        };

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: true, Highlighted: false),
            ],
            showTooltip: true);

        Assert.That(option.Tooltip, Is.Not.Null);
        Assert.That(option.Tooltip!.Trigger, Is.EqualTo("axis"));
        Assert.That(option.Tooltip.AxisPointer.Type, Is.EqualTo("line"));
        Assert.That(option.Tooltip.Confine, Is.True);
        Assert.That(option.Tooltip.AppendToBody, Is.True);
    }

    [Test]
    public void Build_ShouldApplyHighlightedStyling()
    {
        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
        };

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-2)", Smooth: false, Highlighted: true),
            ]);

        var series = option.Series.Single();

        Assert.That(series.Z, Is.EqualTo(3));
        Assert.That(series.LineStyle.Width, Is.EqualTo(3));
        Assert.That(series.AreaStyle.Opacity, Is.EqualTo(0.35));
        Assert.That(series.Emphasis.Focus, Is.EqualTo("none"));
        Assert.That(series.Blur.LineStyle.Opacity, Is.EqualTo(1));
    }

    [Test]
    public void Build_ShouldThrowWhenPropertyMissing()
    {
        var data = new List<SamplePoint> { new("Jan", 100m) };

        var ex = Assert.Throws<InvalidOperationException>(() =>
            LineChartOptionBuilder.Build(
                data,
                xAxisDataKey: "BadKey",
                seriesDefinitions:
                [
                    new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: false, Highlighted: false),
                ]));

        Assert.That(ex!.Message, Does.Contain("could not find property"));
    }

    [Test]
    public void Build_ShouldSupportNumericStringSeriesValues()
    {
        var data = new[]
        {
            new { Month = "Jan", Sales = "102.25" },
            new { Month = "Feb", Sales = "95" },
        };

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: "Month",
            seriesDefinitions:
            [
                new LineSeriesDefinition("Sales", "Sales", "var(--chart-1)", Smooth: false, Highlighted: false),
            ]);

        Assert.That(option.Series[0].Data, Is.EqualTo(new double?[] { 102.25d, 95d }));
    }
}
