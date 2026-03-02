using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineTooltip : ComponentBase, IDisposable
{
    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineTooltip must be nested inside a LineChart component.");

        Parent.RegisterTooltip(this);
    }

    public void Dispose()
    {
        Parent.UnregisterTooltip(this);
    }
}
