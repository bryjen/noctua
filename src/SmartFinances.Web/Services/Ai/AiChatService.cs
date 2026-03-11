using Microsoft.Agents.AI;
using SmartFinances.Web.Models.Ai;
using SmartFinances.Web.Services.Ai.Persistence;

namespace SmartFinances.Web.Services.Ai;

/// <summary>
/// Core chat processing service for Blazor Server.
/// Processes messages and returns streaming formatted updates.
/// The caller is responsible for managing the AgentSession lifecycle (create/load/persist).
/// </summary>
public class AiChatService(
    AIAgent agent,
    MessageFormatter formatter,
    SessionManager sessionManager)
{
    /// <summary>
    /// Process a single message on the provided session and stream formatted responses.
    /// Persists the session after streaming completes.
    /// </summary>
    public async IAsyncEnumerable<FormattedContent> StreamChatAsync(string message, AgentSession session)
    {
        await foreach (var update in agent.RunStreamingAsync(message, session))
        {
            foreach (var content in formatter.FormatUpdate(update))
            {
                if (MessageFormatter.ShouldSkip(content.Category))
                    continue;

                yield return content;
            }
        }

        // Persist session state after the interaction
        await sessionManager.PersistSessionAsync(session);
    }
}
