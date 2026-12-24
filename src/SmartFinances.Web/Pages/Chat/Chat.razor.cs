using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Chat;
using SmartFinances.Services.Ai;

namespace SmartFinances.Web.Pages.Chat;

public partial class Chat : ComponentBase, IDisposable
{
    [Inject] private AiChatState AiChatState { get; set; } = null!;

    [SupplyParameterFromQuery(Name = "sessionId")]
    public string? SessionId { get; set; }

    private List<ChatSession> Sessions => AiChatState.Sessions;

    protected override async Task OnParametersSetAsync()
    {
        await AiChatState.RefreshSessionsAsync();
        StateHasChanged();
    }

    public void Dispose()
    {
    }
}

