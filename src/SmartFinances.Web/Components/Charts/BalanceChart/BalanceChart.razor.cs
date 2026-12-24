using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SmartFinances.Web.Components.Charts.BalanceChart;

public partial class BalanceChart : ComponentBase, IAsyncDisposable
{
    private ElementReference _chartEl;
    private IJSObjectReference? _module;
    private IJSObjectReference? _chart;
    private bool _pendingUpdate;

    [Inject] private IJSRuntime JS { get; set; } = null!;

    [Parameter] public IReadOnlyList<string> Labels { get; set; } = [];
    [Parameter] public IReadOnlyList<double> Balance { get; set; } = [];
    [Parameter] public IReadOnlyList<BalanceSegment>? Segments { get; set; }
    [Parameter] public string Class { get; set; } = "";
    [Parameter] public string Style { get; set; } = "width: 100%;";
    [Parameter] public string DefaultLabel { get; set; } = "Balance";

    protected override void OnParametersSet()
    {
        _pendingUpdate = true;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _module = await JS.InvokeAsync<IJSObjectReference>(
                "import", "./Components/Charts/BalanceChart/BalanceChart.razor.js");
            _chart = await _module.InvokeAsync<IJSObjectReference>("init", _chartEl, BuildPayload());
            _pendingUpdate = false;
            return;
        }

        if (_pendingUpdate && _module is not null && _chart is not null)
        {
            await _module.InvokeVoidAsync("update", _chart, BuildPayload());
            _pendingUpdate = false;
        }
    }

    private object BuildPayload() => new
    {
        labels = Labels,
        balance = Balance,
        segments = Segments?.Select(s => new
        {
            startIndex = s.StartIndex,
            endIndex = s.EndIndex,
            color = s.Color,
            areaColor = s.AreaColor,
        }),
        defaultLabel = DefaultLabel,
    };

    public async ValueTask DisposeAsync()
    {
        if (_module is not null && _chart is not null)
        {
            try { await _module.InvokeVoidAsync("dispose", _chart); }
            catch (JSDisconnectedException) { }
        }
        if (_chart is not null)
        {
            try { await _chart.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
        if (_module is not null)
        {
            try { await _module.DisposeAsync(); }
            catch (JSDisconnectedException) { }
        }
    }
}

public sealed record BalanceSegment(int StartIndex, int EndIndex, string Color, string? AreaColor = null);
