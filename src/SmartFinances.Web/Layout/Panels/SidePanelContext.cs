using Microsoft.AspNetCore.Components;
using SmartFinances.Ui.Ai.Panel;

namespace SmartFinances.Web.Layout.Panels;

public sealed class SidePanelContext : IAiPanelContext
{
    public RenderFragment? Content { get; private set; }
    public string? ActiveId { get; private set; }
    public event Action? OnChanged;

    internal Action? RequestExpand { get; set; }
    internal Action? RequestCollapse { get; set; }

    private Action? _onCleared;

    public bool IsActive(string id) => ActiveId == id;

    public void Show(string id, RenderFragment content, Action? onCleared = null)
    {
        _onCleared = onCleared;
        ActiveId = id;
        Content = content;
        RequestExpand?.Invoke();
        OnChanged?.Invoke();
    }

    public void Clear()
    {
        var callback = _onCleared;
        _onCleared = null;
        ActiveId = null;
        Content = null;
        RequestCollapse?.Invoke();
        callback?.Invoke();
        OnChanged?.Invoke();
    }
}
