using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineYAxis : ComponentBase, IDisposable
{
    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineYAxis must be nested inside a LineChart component.");

        Parent.RegisterYAxis(this);
    }

    public void Dispose()
    {
        Parent.UnregisterYAxis(this);
    }
}
