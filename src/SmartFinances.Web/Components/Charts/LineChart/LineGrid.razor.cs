using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineGrid : ComponentBase, IDisposable
{
    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    [Parameter] public int? Top { get; set; }
    [Parameter] public int? Right { get; set; }
    [Parameter] public int? Bottom { get; set; }
    [Parameter] public int? Left { get; set; }
    [Parameter] public bool ContainLabel { get; set; }

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineGrid must be nested inside a LineChart component.");

        Parent.RegisterGrid(this);
    }

    public void Dispose()
    {
        Parent.UnregisterGrid(this);
    }
}
