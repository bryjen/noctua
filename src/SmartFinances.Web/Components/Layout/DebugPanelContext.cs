using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Components.Layout;

public sealed class DebugPanelContext
{
    public bool Collapsed { get; set; } = true;
    public string ActiveTab { get; set; } = "chats";

    public RenderFragment? ChatsContent { get; set; }
    public RenderFragment? EventsContent { get; set; }
    public RenderFragment? ToolsContent { get; set; }
    public RenderFragment? TracingContent { get; set; }

    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}

