using Microsoft.AspNetCore.Components;
using SmartFinances.Models.Chat;

namespace SmartFinances.Web.Pages.Chat;

public partial class ChatsList : ComponentBase
{
    private string _searchQuery = string.Empty;

    private List<ChatSession> FilteredSessions =>
        AiChatState.Sessions
            .Where(s => s.Title?.Contains(_searchQuery, StringComparison.OrdinalIgnoreCase) ?? false)
            .OrderByDescending(s => s.UpdatedAt)
            .ToList();

    protected override async Task OnInitializedAsync()
    {
        AiChatState.OnSessionsChanged += StateHasChanged;
        await AiChatState.RefreshSessionsAsync();
    }

    private void NewChat()
    {
        NavManager.NavigateTo("/chat");
    }

    private void NavigateToChat(string sessionId)
    {
        NavManager.NavigateTo($"/chat?sessionId={sessionId}");
    }

    private string FormatTime(DateTime dateTime)
    {
        var now = DateTime.UtcNow;
        var diff = now - dateTime.ToUniversalTime();

        if (diff.TotalMinutes < 1) return "just now";
        if (diff.TotalHours < 1) return $"{(int)diff.TotalMinutes} minute{((int)diff.TotalMinutes > 1 ? "s" : "")} ago";
        if (diff.TotalDays < 1) return $"{(int)diff.TotalHours} hour{((int)diff.TotalHours > 1 ? "s" : "")} ago";
        if (diff.TotalDays < 7) return $"{(int)diff.TotalDays} day{((int)diff.TotalDays > 1 ? "s" : "")} ago";
        if (diff.TotalDays < 30) return $"{(int)diff.TotalDays / 7} week{((int)diff.TotalDays / 7 > 1 ? "s" : "")} ago";
        if (diff.TotalDays < 365) return $"{(int)diff.TotalDays / 30} month{((int)diff.TotalDays / 30 > 1 ? "s" : "")} ago";
        return $"{(int)diff.TotalDays / 365} year{((int)diff.TotalDays / 365 > 1 ? "s" : "")} ago";
    }

    public void Dispose()
    {
        AiChatState.OnSessionsChanged -= StateHasChanged;
    }
}
