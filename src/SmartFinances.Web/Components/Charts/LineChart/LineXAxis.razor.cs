using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineXAxis : ComponentBase, IDisposable
{
    private bool _isRegistered;
    private string _lastDataKey = string.Empty;

    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    [Parameter, EditorRequired] public string DataKey { get; set; } = string.Empty;

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineXAxis must be nested inside a LineChart component.");

        Parent.RegisterXAxis(this);
        _isRegistered = true;
        _lastDataKey = DataKey;
    }

    protected override void OnParametersSet()
    {
        if (!_isRegistered)
            return;

        if (!string.Equals(_lastDataKey, DataKey, StringComparison.Ordinal))
        {
            _lastDataKey = DataKey;
            Parent.NotifyConfigurationChanged();
        }
    }

    public void Dispose()
    {
        Parent.UnregisterXAxis(this);
    }
}
