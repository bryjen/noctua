using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineTooltip : ComponentBase, IDisposable
{
    private bool _isRegistered;
    private bool _lastShow = true;
    private bool _lastShowContent = true;

    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    [Parameter] public bool Show { get; set; } = true;
    [Parameter] public bool ShowContent { get; set; } = true;

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineTooltip must be nested inside a LineChart component.");

        Parent.RegisterTooltip(this);
        _isRegistered = true;
        _lastShow = Show;
        _lastShowContent = ShowContent;
    }

    protected override void OnParametersSet()
    {
        if (!_isRegistered)
            return;

        if (_lastShow != Show || _lastShowContent != ShowContent)
        {
            _lastShow = Show;
            _lastShowContent = ShowContent;
            Parent.NotifyConfigurationChanged();
        }
    }

    public void Dispose()
    {
        Parent.UnregisterTooltip(this);
    }
}
