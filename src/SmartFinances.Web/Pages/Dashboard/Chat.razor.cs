using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using SmartFinances.Web.Components.Layout;

namespace SmartFinances.Web.Pages.Dashboard;

public partial class Chat : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = null!;

    // ── Models ────────────────────────────────────────────────────────────────

    public record ChatMessage(string Id, string Content, bool IsUser, DateTime Timestamp);

    public class Conversation
    {
        public string Id   { get; init; } = Guid.NewGuid().ToString();
        public string Title { get; init; } = "";
        public List<ChatMessage> Messages { get; init; } = [];
        public string Preview { get { var c = Messages.LastOrDefault()?.Content ?? ""; return c.Length <= 48 ? c : c[..48] + "…"; } }
        public DateTime LastMessage => Messages.LastOrDefault()?.Timestamp ?? DateTime.Now;
    }

    // ── State ─────────────────────────────────────────────────────────────────

    [CascadingParameter(Name = "DebugPanel")] protected DebugPanelContext DebugPanel { get; set; } = null!;

    protected List<Conversation> Conversations { get; set; } = [];
    protected string ActiveId { get; set; } = "";
    protected string InputText { get; set; } = "";
    protected bool IsTyping { get; set; } = false;

    protected Conversation? Active => Conversations.FirstOrDefault(c => c.Id == ActiveId);

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    protected override void OnParametersSet()
    {
        if (DebugPanel is null) return;

        DebugPanel.InfoContent = RenderInfoContent;
        DebugPanel.EventsContent = builder =>
            builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No events yet.</p>");
        DebugPanel.ToolsContent = builder =>
            builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No tools registered.</p>");
        DebugPanel.TracingContent = builder =>
            builder.AddMarkupContent(0, "<p class=\"text-xs text-muted-foreground italic\">No traces recorded.</p>");

        DebugPanel.NotifyChanged();
    }

    protected override void OnInitialized()
    {
        var c1 = new Conversation { Title = "Budget Analysis" };
        c1.Messages.AddRange([
            new(Guid.NewGuid().ToString(), "Hey, can you give me a quick summary of my spending this month?", true,  DateTime.Now.AddHours(-2)),
            new(Guid.NewGuid().ToString(), "Sure! You've spent $2,845 so far this month. Your biggest categories are Groceries ($350), Housing ($1,200), and Dining Out ($195). You're at 67% of your total budget.", false, DateTime.Now.AddHours(-2).AddSeconds(10)),
            new(Guid.NewGuid().ToString(), "That dining out number seems high. What can I do to bring it down?", true,  DateTime.Now.AddHours(-1).AddMinutes(-45)),
            new(Guid.NewGuid().ToString(), "Your Dining Out budget is $200 and you've already used 97% of it. Try cooking at home a few more nights this week. Even 2 fewer meals out could save you $30–$50.", false, DateTime.Now.AddHours(-1).AddMinutes(-44)),
        ]);

        var c2 = new Conversation { Title = "Savings Goals" };
        c2.Messages.AddRange([
            new(Guid.NewGuid().ToString(), "How am I doing on my emergency fund goal?", true,  DateTime.Now.AddDays(-1)),
            new(Guid.NewGuid().ToString(), "You've saved $12,500 of your $15,000 target — that's 83%! At your current monthly contribution of $500, you'll hit your goal in about 5 months.", false, DateTime.Now.AddDays(-1).AddSeconds(8)),
        ]);

        var c3 = new Conversation { Title = "Investment Tips" };
        c3.Messages.AddRange([
            new(Guid.NewGuid().ToString(), "Should I start investing with my remaining budget?", true,  DateTime.Now.AddDays(-3)),
            new(Guid.NewGuid().ToString(), "Great question! Before investing, make sure you have 3–6 months of expenses covered in your emergency fund. Once that's done, a low-cost index fund is a solid starting point.", false, DateTime.Now.AddDays(-3).AddSeconds(12)),
            new(Guid.NewGuid().ToString(), "Makes sense. What's a good amount to start with?", true,  DateTime.Now.AddDays(-3).AddMinutes(2)),
            new(Guid.NewGuid().ToString(), "Even $50–$100/month consistently beats waiting for a large lump sum. The key is starting early and staying consistent.", false, DateTime.Now.AddDays(-3).AddMinutes(2).AddSeconds(9)),
        ]);

        Conversations = [c1, c2, c3];
        ActiveId = c1.Id;
    }

    // ── Actions ───────────────────────────────────────────────────────────────

    protected void SelectConversation(string id)
    {
        ActiveId = id;
    }

    protected async Task SendMessage()
    {
        var text = InputText.Trim();
        if (string.IsNullOrEmpty(text) || Active is null) return;

        Active.Messages.Add(new(Guid.NewGuid().ToString(), text, true, DateTime.Now));
        InputText = "";
        IsTyping = true;
        StateHasChanged();

        await ScrollToBottomAsync();
        await Task.Delay(1200);

        Active.Messages.Add(new(Guid.NewGuid().ToString(), GetBotResponse(text), false, DateTime.Now));
        IsTyping = false;
        StateHasChanged();

        await ScrollToBottomAsync();
    }

    protected async Task HandleKeyDown(Microsoft.AspNetCore.Components.Web.KeyboardEventArgs e)
    {
        if (e.Key == "Enter" && !e.ShiftKey)
            await SendMessage();
    }

    protected void StartNewConversation()
    {
        var c = new Conversation { Title = $"New Chat {Conversations.Count + 1}" };
        Conversations.Insert(0, c);
        ActiveId = c.Id;
    }

    private async Task ScrollToBottomAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("eval",
                "var el = document.getElementById('chat-messages'); if(el) el.scrollTop = el.scrollHeight;");
        }
        catch { /* ignore disconnect */ }
    }

    // ── Bot responses ─────────────────────────────────────────────────────────

    private int _responseIndex = 0;

    private static readonly string[] BotResponses =
    [
        "Based on your current spending patterns, I'd suggest reviewing your discretionary categories first.",
        "That's a smart approach! Consistency is key when building healthy financial habits.",
        "I can see you're making good progress. Want me to break this down further?",
        "Your numbers look healthy overall. The main area to watch is your month-over-month trend.",
        "Great question! Here's what I'd recommend given your current goals and budget.",
    ];

    private string GetBotResponse(string _)
    {
        var response = BotResponses[_responseIndex % BotResponses.Length];
        _responseIndex++;
        return response;
    }

    protected static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}
