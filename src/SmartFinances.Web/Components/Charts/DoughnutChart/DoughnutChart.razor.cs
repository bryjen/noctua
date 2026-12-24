using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SmartFinances.Web.Components.Charts.DoughnutChart;

public partial class DoughnutChart : ComponentBase, IAsyncDisposable
{
    private ElementReference _chartElement;
    private string _chartId = null!;
    private bool _pendingRender = true;
    private bool _isInitialized = false;

    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter, EditorRequired] public IReadOnlyList<DoughnutChartSlice> Data { get; set; } = [];
    [Parameter] public string Text { get; set; } = string.Empty;
    [Parameter] public string SubText { get; set; } = string.Empty;
    [Parameter] public string Height { get; set; } = "320px";
    [Parameter] public string SeriesName { get; set; } = "Access From";
    [Parameter] public string InnerRadius { get; set; } = "40%";
    [Parameter] public string OuterRadius { get; set; } = "70%";
    [Parameter] public bool ShowLegend { get; set; } = true;
    [Parameter] public EventCallback<DoughnutChartSelection?> OnSelectionChanged { get; set; }

    protected override void OnInitialized()
    {
        _chartId = $"doughnut-{Guid.NewGuid():N}";
    }

    protected override void OnParametersSet()
    {
        _pendingRender = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await JS.InvokeVoidAsync("DoughnutChart.init", _chartId, _chartElement, DotNetObjectReference.Create(this));
            _isInitialized = true;
        }

        if (!_pendingRender)
            return;

        var option = BuildOption();
        await JS.InvokeVoidAsync("DoughnutChart.setOption", _chartId, option);
        _pendingRender = false;
    }

    [JSInvokable]
    public async Task OnSelectionEvent(int dataIndex, string name)
    {
        // Check if deselection (-1 dataIndex means deselected)
        if (dataIndex == -1 || string.IsNullOrEmpty(name))
        {
            await OnSelectionChanged.InvokeAsync(null);
            return;
        }

        var selectedSlice = Data.FirstOrDefault(d => d.Name == name);
        if (selectedSlice != null)
        {
            await OnSelectionChanged.InvokeAsync(new DoughnutChartSelection(selectedSlice.Name, selectedSlice.Value, selectedSlice.Color));
        }
    }

    private object BuildOption()
    {
        var chartData = Data
            .Where(x => x.Value > 0)
            .Select(x =>
            {
                var item = new Dictionary<string, object>
                {
                    { "value", x.Value },
                    { "name", x.Name }
                };
                if (!string.IsNullOrWhiteSpace(x.Color))
                {
                    item["itemStyle"] = new { color = x.Color };
                }
                return (object)item;
            })
            .ToList();

        return new
        {
            title = new
            {
                text = Text,
                subtext = SubText 
            },
            tooltip = new
            {
                show = true,
                appendTo = "body"
            },
            legend = ShowLegend 
                ? new
                {
                    bottom = "5%", left = "center", selectedMode = false,
                    textStyle = new
                    {
                        color = "var(--foreground)"
                    }
                } 
                : null,
            series = new[]
            {
                new
                {
                    name = SeriesName,
                    type = "pie",
                    radius = new[] { InnerRadius, OuterRadius },
                    avoidLabelOverlap = false,
                    animation = true,
                    silent = false,
                    label = new
                    {
                        position = "inner",
                        show = false
                    },
                    emphasis = new
                    {
                        disabled = true  // breaks for some reason
                    },
                    labelLine = new
                    {
                        show = true
                    },
                    selectedMode = "single",
                    data = chartData
                }
            }
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (!_isInitialized)
            return;

        try
        {
            await JS.InvokeVoidAsync("DoughnutChart.dispose", _chartId);
        }
        catch (JSDisconnectedException) { }
    }
}

public sealed record DoughnutChartSlice(string Name, decimal Value, string? Color = null);
public sealed record DoughnutChartSelection(string Name, decimal Value, string? Color = null);
