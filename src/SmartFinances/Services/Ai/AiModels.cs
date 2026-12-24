using Microsoft.Extensions.AI;

namespace SmartFinances.Services.Ai;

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
    public required string CallId { get; set; }
    public required IDictionary<string, object?> Args { get; set; }
    public bool IsCompleted { get; set; }
}

public class ToolResultMessageComponent : MessageComponent
{
    public required FunctionCallContent Call { get; set; }
    public required string ResultValue { get; set; }
}

public class UnknownMessageComponent : MessageComponent
{
    public required string ContentType { get; set; }
    public required string Content { get; set; }
}
