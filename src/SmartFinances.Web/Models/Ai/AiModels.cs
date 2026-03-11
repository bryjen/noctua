using Microsoft.Extensions.AI;

namespace SmartFinances.Web.Models.Ai;

public abstract class BaseChatMessage(string content, ChatRole role)
{
    public string Content { get; set; } = content;
    public ChatRole Role { get; } = role;
    public DateTime Timestamp { get; } = DateTime.Now;
}

public class UserChatMessage(string content) : BaseChatMessage(content, ChatRole.User);

public class AssistantChatMessage(string content) : BaseChatMessage(content, ChatRole.Assistant)
{
    public List<MessageComponent> Components { get; set; } = new();
}

public abstract class MessageComponent;

public class TextMessageComponent : MessageComponent
{
    public required string Content { get; set; }
}

public class ThinkingMessageComponent : MessageComponent
{
    public required string Content { get; set; }
}

public class ToolCallMessageComponent : MessageComponent
{
    public required string FunctionName { get; set; }
}

/// <summary>
/// Legacy record for internal service communication.
/// </summary>
public record FormattedContent(
    ContentCategory Category,
    string Text,
    ChatRole? Role = null,
    string? Metadata = null
);

public class ChatComponentState
{
    public bool RawView { get; set; }
    public bool ShowUnknownTags { get; set; }
    public bool ShowToolCalls { get; set; }
}

public enum ContentCategory
{
    Text,
    Reasoning,
    ToolCall,
    ToolResult,
    Usage,
    Unknown
}
