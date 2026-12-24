
using SmartFinances.Models.Chat;
using SmartFinances.Services.Ai.Persistence;

namespace SmartFinances.Services.Ai;

public class AiChatState(SessionManager sessionManager)
{
    public List<ChatSession> Sessions { get; private set; } = [];

    public event Action? OnSessionsChanged;

    public async Task RefreshSessionsAsync()
    {
        Sessions = await sessionManager.GetSessionsAsync();
        NotifyChanged();
    }

    private void NotifyChanged() => OnSessionsChanged?.Invoke();
}

