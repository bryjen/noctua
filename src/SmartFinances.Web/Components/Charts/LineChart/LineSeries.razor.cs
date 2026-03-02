using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Charts.LineChart;

public partial class LineSeries : ComponentBase, IDisposable
{
    private bool _isRegistered;
    private string _lastDataKey = string.Empty;
    private string _lastName = string.Empty;
    private string _lastColor = string.Empty;
    private bool _lastSmooth;
    private bool _lastHighlighted;

    [CascadingParameter] internal LineChart Parent { get; set; } = default!;

    [Parameter, EditorRequired] public string DataKey { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Name { get; set; } = string.Empty;
    [Parameter, EditorRequired] public string Color { get; set; } = string.Empty;
    [Parameter] public bool Smooth { get; set; }
    [Parameter] public bool Highlighted { get; set; }

    protected override void OnInitialized()
    {
        if (Parent is null)
            throw new InvalidOperationException("LineSeries must be nested inside a LineChart component.");

        Parent.RegisterSeries(this);
        _isRegistered = true;

        _lastDataKey = DataKey;
        _lastName = Name;
        _lastColor = Color;
        _lastSmooth = Smooth;
        _lastHighlighted = Highlighted;
    }

    protected override void OnParametersSet()
    {
        if (!_isRegistered)
            return;

        var hasChanged =
            !string.Equals(_lastDataKey, DataKey, StringComparison.Ordinal) ||
            !string.Equals(_lastName, Name, StringComparison.Ordinal) ||
            !string.Equals(_lastColor, Color, StringComparison.Ordinal) ||
            _lastSmooth != Smooth ||
            _lastHighlighted != Highlighted;

        if (!hasChanged)
            return;

        _lastDataKey = DataKey;
        _lastName = Name;
        _lastColor = Color;
        _lastSmooth = Smooth;
        _lastHighlighted = Highlighted;

        Parent.NotifyConfigurationChanged();
    }

    public void Dispose()
    {
        Parent.UnregisterSeries(this);
    }
}
