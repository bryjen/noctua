using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SmartFinances.Services.Ai;

namespace SmartFinances.Ui.Ai.Services;

/// <summary>
/// Consolidates message component building logic for both streaming and history paths.
/// Handles type detection and component accumulation.
/// </summary>
public class MessageComponentBuilder
{
    private readonly List<MessageComponent> _components = new();
    private readonly Dictionary<string, FunctionCallContent> _callLookup = new();

    /// <summary>
    /// Append a single AIContent object, handling type detection and component merging.
    /// Unsupported types are captured as UnknownMessageComponent for debugging.
    /// </summary>
    public void Append(AIContent content)
    {
        var text = ExtractText(content);

        // TextContent: append to last if same type, else create new
        if (content is TextContent)
        {
            if (string.IsNullOrEmpty(text))
                return;

            var lastComponent = _components.LastOrDefault();
            if (lastComponent is TextMessageComponent textComponent)
            {
                textComponent.Content += text;
            }
            else
            {
                _components.Add(new TextMessageComponent { Content = text });
            }
        }
        // TextReasoningContent: append to last if same type, else create new
        else if (content is TextReasoningContent)
        {
            if (string.IsNullOrEmpty(text))
                return;

            var lastComponent = _components.LastOrDefault();
            if (lastComponent is ThinkingMessageComponent thinkingComponent)
            {
                thinkingComponent.Content += text;
            }
            else
            {
                _components.Add(new ThinkingMessageComponent { Content = text });
            }
        }
        // FunctionCallContent: always create new
        // Comes as a "whole", instead of partially streamed, like for text & reasoning content, for example.
        else if (content is FunctionCallContent functionCallContent)
        {
            if (string.IsNullOrEmpty(text))
                return;

            _callLookup[functionCallContent.CallId] = functionCallContent;
            _components.Add(new ToolCallMessageComponent
            {
                FunctionName = functionCallContent.Name,
                CallId = functionCallContent.CallId,
                Args = functionCallContent.Arguments ?? new Dictionary<string, object?>(),
            });
        }
        // FunctionResultContent: create dedicated result component
        // Comes as a "whole", instead of partially streamed, like for text & reasoning content, for example.
        else if (content is FunctionResultContent result)
        {
            var resultValue = result.Result is null ? "(empty)" : JsonSerializer.Serialize(result.Result);
            var callId = result.CallId ?? string.Empty;

            if (_callLookup.TryGetValue(callId, out var call))
            {
                _components.Add(new ToolResultMessageComponent
                {
                    Call = call,
                    ResultValue = resultValue
                });

                var toolCall = _components.OfType<ToolCallMessageComponent>()
                    .FirstOrDefault(c => c.CallId == callId);
                if (toolCall is not null)
                    toolCall.IsCompleted = true;
            }
        }
        // Unsupported types: capture for debugging
        else
        {
            var contentType = content.GetType().Name;
            var contentStr = SerializeContent(content);
            _components.Add(new UnknownMessageComponent { ContentType = contentType, Content = contentStr });
        }
    }

    /// <summary>
    /// Process a full ChatMessage at once (for history load).
    /// </summary>
    public void AppendMessage(ChatMessage message)
    {
        foreach (var content in message.Contents)
            Append(content);
    }

    /// <summary>
    /// Process a streaming update chunk (for live updates).
    /// </summary>
    public void AppendUpdate(AgentResponseUpdate update)
    {
        foreach (var content in update.Contents)
            Append(content);
    }

    /// <summary>
    /// Get all accumulated components (read-only).
    /// </summary>
    public IReadOnlyList<MessageComponent> Build() => _components.AsReadOnly();

    /// <summary>
    /// Clear all components and start over.
    /// </summary>
    public void Reset()
    {
        _components.Clear();
        _callLookup.Clear();
    }

    /// <summary>
    /// Extract displayable text from content.
    /// </summary>
    private string ExtractText(AIContent content)
    {
        return content switch
        {
            TextContent textContent => textContent.Text,
            TextReasoningContent reasoningContent => reasoningContent.Text,
            FunctionCallContent functionCall => functionCall.Name,
            _ => string.Empty
        };
    }

    /// <summary>
    /// Serialize unknown content types for debugging display.
    /// </summary>
    private string SerializeContent(AIContent content)
    {
        return content switch
        {
            FunctionResultContent fr => $"CallId: {fr.CallId}, Result: {fr.Result}",
            UsageContent usage => $"Input: {usage.Details.InputTokenCount}, Output: {usage.Details.OutputTokenCount}, Total: {usage.Details.TotalTokenCount}",
            _ => content.ToString() ?? "(empty)"
        };
    }
}
