using System.Runtime.CompilerServices;
using Microsoft.Agents.AI;
using SmartFinances.Services.Ai.Persistence;

namespace SmartFinances.Services.Ai;

/// <summary>
/// Core chat processing service for Blazor Server.
/// Processes messages and returns streaming raw updates.
/// The caller is responsible for managing the AgentSession lifecycle (create/load/persist).
/// </summary>
public class AiChatService(
    AIAgent agent,
    SessionManager sessionManager)
{
    /// <summary>
    /// Process a single message on the provided session and stream raw response updates.
    /// Persists the session after streaming completes (skipped if ct is cancelled).
    /// </summary>
    public async IAsyncEnumerable<AgentResponseUpdate> StreamChatAsync(
        string message,
        AgentSession session,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        await foreach (var update in agent.RunStreamingAsync(message, session, null, ct))
        {
            ct.ThrowIfCancellationRequested();
            yield return update;
        }

        // Persist session state after the interaction.
        // Not reached on cancellation — OperationCanceledException unwinds the iterator first.
        await sessionManager.PersistSessionAsync(session);
    }
}
