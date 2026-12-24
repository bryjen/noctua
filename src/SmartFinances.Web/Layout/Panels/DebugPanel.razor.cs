using Microsoft.AspNetCore.Components;
using SmartFinances.Services.Ai.Debug;

namespace SmartFinances.Web.Layout.Panels;

public partial class DebugPanel : ComponentBase, IDisposable
{
    [Inject]
    private AgentDiagnosticService DiagnosticService { get; set; } = null!;

    private string _activeTab = "events";

    protected override void OnInitialized()
    {
        DiagnosticService.OnDataChanged += OnDiagnosticsChanged;
    }

    private void OnDiagnosticsChanged()
    {
        InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        var handler = DiagnosticService.OnDataChanged;
        handler -= OnDiagnosticsChanged;
        DiagnosticService.OnDataChanged = handler ?? (() => { });
    }
}

public sealed class DebugPanelContext
{
    public bool Collapsed { get; set; } = true;
    public string ActiveTab { get; set; } = "events";

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
