using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineChart : ComponentBase, IAsyncDisposable
{
    private readonly List<LineSeries> _series = [];
    private ElementReference _chartElement;

    private IJSObjectReference? _module;
    private IJSObjectReference? _chart;

    private bool _pendingRender = true;

    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter, EditorRequired] public object Data { get; set; } = default!;
    [Parameter] public string Height { get; set; } = "300px";
    [Parameter] public LineChartHoverPanel? HoverPanel { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }

    internal LineXAxis? XAxis { get; private set; }
    internal LineYAxis? YAxis { get; private set; }
    internal LineTooltip? Tooltip { get; private set; }
    internal LineGrid? Grid { get; private set; }

    internal void RegisterXAxis(LineXAxis xAxis)
    {
        XAxis = xAxis;
        NotifyConfigurationChanged();
    }

    internal void UnregisterXAxis(LineXAxis xAxis)
    {
        if (ReferenceEquals(XAxis, xAxis))
        {
            XAxis = null;
            NotifyConfigurationChanged();
        }
    }

    internal void RegisterYAxis(LineYAxis yAxis)
    {
        YAxis = yAxis;
        NotifyConfigurationChanged();
    }

    internal void UnregisterYAxis(LineYAxis yAxis)
    {
        if (ReferenceEquals(YAxis, yAxis))
        {
            YAxis = null;
            NotifyConfigurationChanged();
        }
    }

    internal void RegisterGrid(LineGrid grid)
    {
        Grid = grid;
        NotifyConfigurationChanged();
    }

    internal void UnregisterGrid(LineGrid grid)
    {
        if (ReferenceEquals(Grid, grid))
        {
            Grid = null;
            NotifyConfigurationChanged();
        }
    }

    internal void RegisterTooltip(LineTooltip tooltip)
    {
        Tooltip = tooltip;
        NotifyConfigurationChanged();
    }

    internal void UnregisterTooltip(LineTooltip tooltip)
    {
        if (ReferenceEquals(Tooltip, tooltip))
        {
            Tooltip = null;
            NotifyConfigurationChanged();
        }
    }

    internal void RegisterSeries(LineSeries series)
    {
        if (_series.Contains(series))
            return;

        _series.Add(series);
        NotifyConfigurationChanged();
    }

    internal void UnregisterSeries(LineSeries series)
    {
        if (_series.Remove(series))
            NotifyConfigurationChanged();
    }

    internal void NotifyConfigurationChanged()
    {
        _pendingRender = true;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override void OnParametersSet()
    {
        _pendingRender = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _module = await JS.InvokeAsync<IJSObjectReference>(
                "import", "./Components/Charts/LineChart/LineChart.razor.js");

            _chart = await _module.InvokeAsync<IJSObjectReference>("init", _chartElement);
            _pendingRender = true;
        }

        if (!_pendingRender || _module is null || _chart is null)
            return;

        if (XAxis is null)
            throw new InvalidOperationException("LineChart requires exactly one LineXAxis child component.");

        if (_series.Count == 0)
            throw new InvalidOperationException("LineChart requires at least one LineSeries child component.");

        var definitions = _series
            .Select(s => new LineSeriesDefinition(
                DataKey: s.DataKey,
                Name: s.Name,
                Color: s.Color,
                Smooth: s.Smooth,
                Highlighted: s.Highlighted))
            .ToList();

        var options = LineChartOptionBuilder.Build(Data, XAxis.DataKey, definitions, Tooltip, Grid);
        await _module.InvokeVoidAsync("setOption", _chart, options, BuildHoverPayload(options));

        _pendingRender = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is not null && _chart is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("dispose", _chart);
            }
            catch (JSDisconnectedException)
            {
                // Blazor circuit already gone.
            }
        }

        if (_chart is not null)
        {
            try
            {
                await _chart.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Blazor circuit already gone.
            }
        }

        if (_module is not null)
        {
            try
            {
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            {
                // Blazor circuit already gone.
            }
        }
    }

    private object? BuildHoverPayload(LineChartOption options)
    {
        if (HoverPanel is null)
            return null;

        return new
        {
            labelId = HoverPanel.LabelId,
            valueId = HoverPanel.ValueId,
            centsId = HoverPanel.CentsId,
            colorId = HoverPanel.ColorId,
            startId = HoverPanel.StartId,
            endId = HoverPanel.EndId,
            deltaId = HoverPanel.DeltaId,
            defaultLabel = HoverPanel.DefaultLabel,
            seriesIndex = HoverPanel.SeriesIndex,
        };
    }
}

public sealed class LineChartHoverPanel
{
    public string? LabelId { get; init; }
    public string? ValueId { get; init; }
    public string? CentsId { get; init; }
    public string? ColorId { get; init; }
    public string? StartId { get; init; }
    public string? EndId { get; init; }
    public string? DeltaId { get; init; }
    public string? DefaultLabel { get; init; }
    public int SeriesIndex { get; init; }
}
