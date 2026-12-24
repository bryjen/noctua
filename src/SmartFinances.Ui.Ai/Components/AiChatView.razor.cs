using Microsoft.Agents.AI;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.AI;
using Microsoft.JSInterop;
using SmartFinances.Ui.Ai.Services;
using SmartFinances.Ui.Ai.Components;
using SmartFinances.Services.Ai;
using SmartFinances.Services.Ai.Persistence;

namespace SmartFinances.Ui.Ai;

public partial class AiChatView : ComponentBase
{
    [Parameter]
    public string Class { get; set; } = "";
    [Parameter]
    public string? SessionId { get; set; }

    [Inject] private AiChatState AiChatState { get; set; } = null!;
    [Inject] private AiChatService ChatService { get; set; } = null!;
    [Inject] private SessionManager SessionManager { get; set; } = null!;
    [Inject] private NavigationManager Nav { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private bool _generatingResponse = false;
    private string? _error = null;
    private CancellationTokenSource? _cts;
    private List<BaseChatMessage> _messages = new();
    private string _messagesId = $"chat-messages-{Guid.NewGuid():N}";
    private ChatComponentState _chatComponentState = new();

    // Hold the live AgentSession object for the duration of this component
    private AgentSession? _session;
    private string? _loadedSessionId;

    protected override void OnInitialized()
    {
        // Subscribe to state changes so we re-render when debug flags change
        _chatComponentState.OnStateChanged += StateHasChanged;
    }

    protected override async Task OnParametersSetAsync()
    {
        // Only re-initialize when SessionId parameter actually changes
        if (_session is not null && _loadedSessionId == SessionId) return;

        _loadedSessionId = SessionId;
        _error = null;
        _messages.Clear();

        if (string.IsNullOrEmpty(SessionId))
        {
            // No session ID → start a fresh session
            _session = await SessionManager.CreateNewSessionAsync();
        }
        else
        {
            // Session ID present → load from DB, show error if not found
            try
            {
                _session = await SessionManager.LoadSessionAsync(SessionId);
                await LoadHistoryAsync(SessionId);
            }
            catch (ArgumentException)
            {
                _error = $"Session '{SessionId}' was not found.";
            }
            catch (UnauthorizedAccessException)
            {
                _error = "You do not have access to this session.";
            }
        }

        StateHasChanged();
    }

    private async Task LoadHistoryAsync(string sessionId)
    {
        var history = await SessionManager.GetSessionHistoryAsync(sessionId);

        var historyBuilder = new MessageComponentBuilder();
        AssistantChatMessage? pendingAssistant = null;

        void FlushAssistant()
        {
            if (pendingAssistant is null) return;
            foreach (var component in historyBuilder.Build())
                pendingAssistant.Components.Add(component);
            _messages.Add(pendingAssistant);
            pendingAssistant = null;
            historyBuilder.Reset();
        }

        foreach (var msg in history)
        {
            if (msg.Role == ChatRole.User)
            {
                FlushAssistant();
                _messages.Add(new UserChatMessage(msg.Text ?? ""));
            }
            else if (msg.Role == ChatRole.Assistant || msg.Role == ChatRole.Tool)
            {
                pendingAssistant ??= new AssistantChatMessage("");
                historyBuilder.AppendMessage(msg);
            }
        }

        FlushAssistant();

        await ScrollToBottomAsync();
    }

    private void CancelGeneration()
    {
        _cts?.Cancel();
    }

    private async Task SendMessage(string userPrompt)
    {
        if (string.IsNullOrWhiteSpace(userPrompt) || _session is null) return;

        _messages.Add(new UserChatMessage(userPrompt));
        StateHasChanged();
        await ScrollToBottomAsync();

        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            AssistantChatMessage? activeMessage = null;
            var builder = new MessageComponentBuilder();

            _generatingResponse = true;
            StateHasChanged();
            await foreach (var update in ChatService.StreamChatAsync(userPrompt, _session, ct))
            {

                if (activeMessage == null)
                {
                    activeMessage = new AssistantChatMessage("");
                    _messages.Add(activeMessage);
                }

                builder.AppendUpdate(update);
                activeMessage.Components.Clear();
                foreach (var component in builder.Build())
                {
                    activeMessage.Components.Add(component);
                }

                StateHasChanged();
                await ScrollToBottomAsync();
            }

            // If this was a new session (no SessionId in URL yet), navigate to the persisted session URL
            if (string.IsNullOrEmpty(SessionId))
            {
                var historyProvider = _session.GetService<DbChatHistoryProvider>();
                if (historyProvider?.SessionDbKey is string key)
                {
                    // Notify state before navigating
                    await AiChatState.RefreshSessionsAsync();
                    _loadedSessionId = key;                                       // Set before navigate to skip reload guard
                    // Replace so Back button works naturally
                    Nav.NavigateTo($"/chat?sessionId={key}", replace: true);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // User cancelled — keep partial content, do nothing else
        }
        catch (Exception ex)
        {
            var errorMsg = new AssistantChatMessage($"Error: {ex.Message}");
            errorMsg.Components.Add(new TextMessageComponent { Content = $"Error: {ex.Message}" });
            _messages.Add(errorMsg);
        }
        finally
        {
            _generatingResponse = false;
            _cts?.Dispose();
            _cts = null;
            StateHasChanged();
            await ScrollToBottomAsync();
        }
    }

    private async Task ScrollToBottomAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("shadcnScrollUtils.scrollToBottom", _messagesId);
        }
        catch
        {
            try
            {
                await JS.InvokeVoidAsync("eval", $"var el = document.getElementById('{_messagesId}'); if(el) el.scrollTop = el.scrollHeight;");
            }
            catch { }
        }
    }

    public void Dispose()
    {
        _chatComponentState.OnStateChanged -= StateHasChanged;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }
}
