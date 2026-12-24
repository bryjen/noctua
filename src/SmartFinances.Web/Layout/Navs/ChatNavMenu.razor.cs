using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ShadcnBlazor.Components.Shared;
using SmartFinances.Models.Chat;
using SmartFinances.Services.Ai;
using SmartFinances.Services.Ai.Persistence;

namespace SmartFinances.Web.Layout.Navs;

public partial class ChatNavMenu : ShadcnComponentBase
{
    [Parameter]
    public string? ActiveSessionId { get; set; }

    [Inject]
    private AiChatState AiChatState { get; set; } = null!;
    [Inject]
    private SessionManager SessionManager { get; set; } = null!;
    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;
    [Inject]
    private IJSRuntime Js { get; set; } = null!;
    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    private List<ChatSession> Sessions => AiChatState.Sessions;

    protected override async Task OnInitializedAsync()
    {
        AiChatState.OnSessionsChanged += StateHasChanged;
        await AiChatState.RefreshSessionsAsync();
    }

    private void NavigateToSession(string id)
    {
        NavigationManager.NavigateTo($"/chat?sessionId={id}");
    }

    private void StartNewConversation()
    {
        NavigationManager.NavigateTo("/chat");
    }

    private async Task DeleteSession(string id)
    {
        await SessionManager.DeleteSessionAsync(id);
        await AiChatState.RefreshSessionsAsync();

        if (ActiveSessionId == id)
        {
            NavigationManager.NavigateTo("/chat");
        }
        else
        {
            StateHasChanged();
        }
    }

    private async Task RenameSession(ChatSession session)
    {
        var newTitle = await Js.InvokeAsync<string>("prompt", "Enter new chat name:", session.Title ?? $"Chat {Truncate(session.Id, 8)}");
        if (!string.IsNullOrWhiteSpace(newTitle))
        {
            await SessionManager.UpdateSessionTitleAsync(session.Id, newTitle);
            await AiChatState.RefreshSessionsAsync();
            StateHasChanged();
        }
    }

    private void ShareSession(string id)
    {
        // TODO: Implement share functionality (e.g., generate shareable link)
    }

    private static string Truncate(string s, int max) =>
        s?.Length <= max ? s : s?[..max] + "…";

    public void Dispose()
    {
        AiChatState.OnSessionsChanged -= StateHasChanged;
    }
}

