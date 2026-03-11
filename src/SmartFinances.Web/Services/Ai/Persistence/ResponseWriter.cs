using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using SmartFinances.Web.Models.Ai;

namespace SmartFinances.Web.Services.Ai.Persistence;

/// <summary>
/// Base class for writing agent responses. Uses MessageFormatter for transformation,
/// delegates presentation to concrete implementations.
/// </summary>
public abstract partial class ResponseWriter(MessageFormatter formatter)
{
    // Out-of-band events are emitted directly to the stream during plugin execution
    // and are never part of any ChatMessage. We buffer them here so DbChatHistoryProvider can append them
    // to the assistant message before persisting.
    private readonly List<string> _emittedRaw = [];

    /// <summary>
    /// Write a streaming update chunk.
    /// </summary>
    internal async Task WriteChunkAsync(AgentResponseUpdate update, CancellationToken cancellationToken = default)
    {
        var formatted = formatter.FormatUpdate(update);
        foreach (var content in formatted)
        {
            if (MessageFormatter.ShouldSkip(content.Category))
                continue;
            await WriteCoreAsync(content, cancellationToken);
        }
    }

    /// <summary>
    /// Write a stored message (for history display).
    /// </summary>
    internal async Task WriteMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        var formatted = formatter.FormatMessage(message);
        foreach (var content in formatted)
        {
            if (MessageFormatter.ShouldSkip(content.Category))
                continue;
            await WriteCoreAsync(content, cancellationToken);
        }
    }

    /// <summary>
    /// Complete the response writing.
    /// </summary>
    internal async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        await CompleteCoreAsync(cancellationToken);
    }

    /// <summary>
    /// Reset state between responses.
    /// </summary>
    public virtual Task ResetState() => Task.CompletedTask;

    /// <summary>
    /// Emits a structured NDJSON event to the stream and records it for persistence.
    /// </summary>
    internal async Task EmitRawAsync(string tag, string serialized, CancellationToken cancellationToken)
    {
        var type = ToSnakeCase(tag);
        string line;
        if (serialized.TrimStart().StartsWith('{'))
            line = $"{{\"type\":\"{type}\",\"data\":{serialized}}}\n";
        else
            line = $"{{\"type\":\"{type}\",\"name\":{JsonSerializer.Serialize(serialized)}}}\n";

        _emittedRaw.Add(line);
        await WriteRawAsync(line, cancellationToken);
    }

    /// <summary>
    /// Returns all out-of-band events emitted this turn and clears the buffer.
    /// </summary>
    internal IReadOnlyList<string> DrainEmittedRaw()
    {
        var copy = _emittedRaw.ToList();
        _emittedRaw.Clear();
        return copy;
    }

    protected abstract Task WriteRawAsync(string text, CancellationToken cancellationToken);

    protected abstract Task WriteCoreAsync(FormattedContent content, CancellationToken cancellationToken);

    protected abstract Task CompleteCoreAsync(CancellationToken cancellationToken);

    private static string ToSnakeCase(string s) =>
        Regex.Replace(s, "(?<=.)([A-Z])", "_$1").ToLower();
}
