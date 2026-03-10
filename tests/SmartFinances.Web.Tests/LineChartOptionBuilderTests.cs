using SmartFinances.Web.Components.Charts.LineChart;

namespace SmartFinances.Web.Tests;

public class LineChartOptionBuilderTests
{
    private sealed record SamplePoint(string Month, decimal Sales, string? Optional = null);

    [Test]
    public void Build_ShouldCreateCategoryAxisAndSeriesData()
    {
        Console.WriteLine("\n=== Build_ShouldCreateCategoryAxisAndSeriesData ===");

        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
            new("Feb", 125.5m),
            new("Mar", 95m),
        };
        Console.WriteLine($"Input: 3 data points (Jan: 100, Feb: 125.5, Mar: 95)");
        Console.WriteLine($"Series definition: Sales (smooth: true, highlighted: false)");

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: true, Highlighted: false),
            ]);

        Console.WriteLine($"Expected: XAxis type='category', YAxis type='value', Categories=['Jan','Feb','Mar'], Series count=1, Data=[100,125.5,95], Smooth=true, LineWidth=2, AreaOpacity=0.15, Tooltip=null");
        Console.WriteLine($"Actual: XAxis type='{option.XAxis.Type}', YAxis type='{option.YAxis.Type}', Categories=[{string.Join(",", option.XAxis.Data ?? [])}], Series count={option.Series.Count}, Data=[{string.Join(",", option.Series[0].Data)}], Smooth={option.Series[0].Smooth}, LineWidth={option.Series[0].LineStyle.Width}, AreaOpacity={option.Series[0].AreaStyle.Opacity}, Tooltip={option.Tooltip}");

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
        Console.WriteLine("\n=== Build_ShouldAddTooltip_WhenEnabled ===");

        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
        };
        Console.WriteLine($"Input: 1 data point (Jan: 100)");
        Console.WriteLine($"Options: showTooltip=true");

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: true, Highlighted: false),
            ],
            showTooltip: true);

        Console.WriteLine($"Expected: Tooltip is not null, Trigger='axis', AxisPointer.Type='line', Confine=true, AppendToBody=true");
        Console.WriteLine($"Actual: Tooltip is {(option.Tooltip == null ? "null" : "not null")}, Trigger='{option.Tooltip?.Trigger}', AxisPointer.Type='{option.Tooltip?.AxisPointer.Type}', Confine={option.Tooltip?.Confine}, AppendToBody={option.Tooltip?.AppendToBody}");

        Assert.That(option.Tooltip, Is.Not.Null);
        Assert.That(option.Tooltip!.Trigger, Is.EqualTo("axis"));
        Assert.That(option.Tooltip.AxisPointer.Type, Is.EqualTo("line"));
        Assert.That(option.Tooltip.Confine, Is.True);
        Assert.That(option.Tooltip.AppendToBody, Is.True);
    }

    [Test]
    public void Build_ShouldApplyHighlightedStyling()
    {
        Console.WriteLine("\n=== Build_ShouldApplyHighlightedStyling ===");

        var data = new List<SamplePoint>
        {
            new("Jan", 100m),
        };
        Console.WriteLine($"Input: 1 data point (Jan: 100)");
        Console.WriteLine($"Series definition: Sales (smooth: false, highlighted: true)");

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: nameof(SamplePoint.Month),
            seriesDefinitions:
            [
                new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-2)", Smooth: false, Highlighted: true),
            ]);

        var series = option.Series.Single();

        Console.WriteLine($"Expected: Z=3, LineWidth=3, AreaOpacity=0.35, Emphasis.Focus='none', Blur.LineStyle.Opacity=1");
        Console.WriteLine($"Actual: Z={series.Z}, LineWidth={series.LineStyle.Width}, AreaOpacity={series.AreaStyle.Opacity}, Emphasis.Focus='{series.Emphasis.Focus}', Blur.LineStyle.Opacity={series.Blur.LineStyle.Opacity}");

        Assert.That(series.Z, Is.EqualTo(3));
        Assert.That(series.LineStyle.Width, Is.EqualTo(3));
        Assert.That(series.AreaStyle.Opacity, Is.EqualTo(0.35));
        Assert.That(series.Emphasis.Focus, Is.EqualTo("none"));
        Assert.That(series.Blur.LineStyle.Opacity, Is.EqualTo(1));
    }

    [Test]
    public void Build_ShouldThrowWhenPropertyMissing()
    {
        Console.WriteLine("\n=== Build_ShouldThrowWhenPropertyMissing ===");

        var data = new List<SamplePoint> { new("Jan", 100m) };
        Console.WriteLine($"Input: 1 data point (Jan: 100)");
        Console.WriteLine($"Attempting to use xAxisDataKey='BadKey' (does not exist on SamplePoint)");

        var ex = Assert.Throws<InvalidOperationException>(() =>
            LineChartOptionBuilder.Build(
                data,
                xAxisDataKey: "BadKey",
                seriesDefinitions:
                [
                    new LineSeriesDefinition(nameof(SamplePoint.Sales), "Sales", "var(--chart-1)", Smooth: false, Highlighted: false),
                ]));

        Console.WriteLine($"Expected: InvalidOperationException thrown with message containing 'could not find property'");
        Console.WriteLine($"Actual: InvalidOperationException thrown with message: {ex!.Message}");

        Assert.That(ex!.Message, Does.Contain("could not find property"));
    }

    [Test]
    public void Build_ShouldSupportNumericStringSeriesValues()
    {
        Console.WriteLine("\n=== Build_ShouldSupportNumericStringSeriesValues ===");

        var data = new[]
        {
            new { Month = "Jan", Sales = "102.25" },
            new { Month = "Feb", Sales = "95" },
        };
        Console.WriteLine($"Input: 2 data points with numeric string values (Jan: '102.25', Feb: '95')");

        var option = LineChartOptionBuilder.Build(
            data,
            xAxisDataKey: "Month",
            seriesDefinitions:
            [
                new LineSeriesDefinition("Sales", "Sales", "var(--chart-1)", Smooth: false, Highlighted: false),
            ]);

        Console.WriteLine($"Expected: Series data converted to doubles [102.25, 95]");
        Console.WriteLine($"Actual: Series data is [{string.Join(", ", option.Series[0].Data)}]");

        Assert.That(option.Series[0].Data, Is.EqualTo(new double?[] { 102.25d, 95d }));
    }
}
