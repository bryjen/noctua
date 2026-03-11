using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Components.Layout;

public partial class DebugPanel : ShadcnComponentBase
{
    [Parameter] public bool Collapsed { get; set; } = false;
    [Parameter] public EventCallback OnToggle { get; set; }
    [Parameter] public string ActiveTab { get; set; } = "chats";
    [Parameter] public EventCallback<string> ActiveTabChanged { get; set; }
    [Parameter] public RenderFragment? ChatsContent { get; set; }
    [Parameter] public RenderFragment? EventsContent { get; set; }
    [Parameter] public RenderFragment? ToolsContent { get; set; }
    [Parameter] public RenderFragment? TracingContent { get; set; }
}
