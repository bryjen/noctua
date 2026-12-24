using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace SmartFinances.Services.Ai.Debug;


public class AgentDiagnosticService
{
    public Action OnDataChanged { get; set; } = () => {};

    public List<Diagnostic> Diagnostics { get; private set; } = [];
    private Dictionary<string, (DateTime StartTime, FunctionCallDiagnostic CallDiag)> _activeCalls = [];

#region Callbacks
// callbacks to be passed into middleware
// only writes to the current data

    public void PreInvocationLogCallback(AIAgent agent, FunctionInvocationContext context)
    {
        var time = TimeOnly.FromDateTime(DateTime.Now);
        var callId = Guid.NewGuid().ToString("N").Substring(0, 16).ToUpper();
        var callDiag = new FunctionCallDiagnostic(time, agent.Name ?? string.Empty, context, callId);
        _activeCalls[callId] = (DateTime.UtcNow, callDiag);
        Diagnostics.Add(callDiag);
        OnDataChanged.Invoke();
    }

    public void PostInvocationLogCallback(AIAgent agent, FunctionInvocationContext context, object? result)
    {
        var time = TimeOnly.FromDateTime(DateTime.Now);
        var callId = _activeCalls.Keys.LastOrDefault() ?? "";
        var executionMs = _activeCalls.TryGetValue(callId, out var call)
            ? (long)(DateTime.UtcNow - call.StartTime).TotalMilliseconds
            : 0;

        var returnDiag = new FunctionReturnDiagnostic(time, agent.Name ?? string.Empty, context, result, callId, executionMs);
        Diagnostics.Add(returnDiag);
        _activeCalls.Remove(callId);
        OnDataChanged.Invoke();
    }

    public void OnAfterChatResponseUpdate(ChatResponseUpdate update)
    {
        var time = TimeOnly.FromDateTime(DateTime.Now);

        var contentDiagnostics = update.Contents
            .Where(content => content is not (TextContent or FunctionCallContent or FunctionResultContent))
            .Select(content => new ContentDiagnostic(time, string.Empty, content))
            .ToList();
        Diagnostics.AddRange(contentDiagnostics);
        OnDataChanged.Invoke();
    }
#endregion
}

public record Diagnostic(TimeOnly Timestamp, string AgentDescriptor);

public record FunctionCallDiagnostic(
    TimeOnly Timestamp,
    string AgentDescriptor,
    FunctionInvocationContext Context,
    string CallId = "")
    : Diagnostic(Timestamp, AgentDescriptor);

public record FunctionReturnDiagnostic(
    TimeOnly Timestamp,
    string AgentDescriptor,
    FunctionInvocationContext Context,
    object? Result,
    string CallId = "",
    long ExecutionMilliseconds = 0)
    : Diagnostic(Timestamp, AgentDescriptor);

public record ContentDiagnostic(
    TimeOnly Timestamp,
    string AgentDescriptor,
    AIContent RawContent)
    : Diagnostic(Timestamp, AgentDescriptor);
