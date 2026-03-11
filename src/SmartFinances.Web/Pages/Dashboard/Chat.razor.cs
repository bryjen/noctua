using Microsoft.AspNetCore.Components;
using SmartFinances.Web.Components.Layout;
using SmartFinances.Web.Models.EfCore.Ai;
using SmartFinances.Web.Services.Ai.Persistence;

namespace SmartFinances.Web.Pages.Dashboard;

public partial class Chat : ComponentBase
{
    [Inject] private SessionManager SessionManager { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;

    [Parameter] public string? SessionId { get; set; }

    [CascadingParameter(Name = "DebugPanel")] protected DebugPanelContext DebugPanel { get; set; } = null!;

    protected List<SessionEntity> Sessions { get; set; } = [];

    protected override async Task OnParametersSetAsync()
    {
        if (DebugPanel is not null)
        {
            DebugPanel.ChatsContent = RenderChatsContent;
            DebugPanel.EventsContent = builder =>
                builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No events yet.</p>");
            DebugPanel.ToolsContent = builder =>
                builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No tools registered.</p>");
            DebugPanel.TracingContent = builder =>
                builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No traces recorded.</p>");

            DebugPanel.NotifyChanged();
        }

        Sessions = await SessionManager.GetSessionsAsync();
    }

    protected void NavigateToSession(string id)
    {
        Nav.NavigateTo($"/dashboard/chat/{id}");
    }

    protected void StartNewConversation()
    {
        Nav.NavigateTo("/dashboard/chat");
    }

    protected static string Truncate(string s, int max) =>
        s?.Length <= max ? s : s?[..max] + "…";
}
