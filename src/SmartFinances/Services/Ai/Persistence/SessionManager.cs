using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using SmartFinances.Data;
using SmartFinances.Models.Chat;
using SmartFinances.Services.User.Context;
using AIMessage = Microsoft.Extensions.AI.ChatMessage;
using DbChatMessage = SmartFinances.Models.Chat.ChatMessage;

namespace SmartFinances.Services.Ai.Persistence;

/// <summary>
/// Pure business logic for session management.
/// </summary>
public class SessionManager(
    IServiceScopeFactory serviceScopeFactory,
    AIAgent agent,
    AiState aiState,
    IUserContext userContext)
{
    private async Task EnsureAiStateInitializedAsync()
    {
        if (aiState.UserId == Guid.Empty)
        {
            try
            {
                aiState.UserId = await userContext.GetCurrentUserIdAsync();
            }
            catch (UnauthorizedAccessException)
            {
                // Unauthenticated user
            }
        }
    }

    public async Task<List<ChatSession>> GetSessionsAsync()
    {
        await EnsureAiStateInitializedAsync();


        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Sessions
            .Where(s => s.UserId == aiState.UserId)
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<AIMessage>> GetSessionHistoryAsync(string sessionId)
    {
        await EnsureAiStateInitializedAsync();

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var messages = await dbContext.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Timestamp)
            .ToListAsync();

        var options = new JsonSerializerOptions
        {
            UnknownTypeHandling = JsonUnknownTypeHandling.JsonElement,
            PropertyNameCaseInsensitive = true
        };

        return messages
            .Select(m => JsonSerializer.Deserialize<AIMessage>(m.SerializedMessage!, options))
            .Where(m => m is not null)
            .Cast<AIMessage>()
            .ToList();
    }

    public async Task<AgentSession> CreateNewSessionAsync()
    {
        await EnsureAiStateInitializedAsync();
        return await agent.GetNewSessionAsync();
    }

    public async Task<AgentSession> LoadSessionAsync(string sessionId)
    {
        await EnsureAiStateInitializedAsync();

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var sessionEntity = await dbContext.Sessions.FindAsync(sessionId);
        if (sessionEntity == null)
        {
            throw new ArgumentException($"Session {sessionId} not found");
        }

        if (sessionEntity.UserId != null && sessionEntity.UserId != aiState.UserId)
        {
            throw new UnauthorizedAccessException($"Session {sessionId} does not belong to the current user");
        }

        var stateJson = JsonSerializer.Deserialize<JsonElement>(sessionEntity.SerializedState);
        var session = await agent.DeserializeSessionAsync(stateJson);

        return session;
    }



    public async Task UpdateSessionTitleAsync(string sessionId, string title)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var session = await dbContext.Sessions.FindAsync(sessionId);
        if (session != null)
        {
            session.Title = title;
            session.UpdatedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task DeleteSessionAsync(string sessionId)
    {
        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Remove the session entity
        var session = await dbContext.Sessions.FindAsync(sessionId);
        if (session != null)
        {
            // Remove associated chat messages as well (cascading delete if configured, or manual)
            var messages = await dbContext.ChatMessages
                .Where(m => m.SessionId == sessionId)
                .ToListAsync();
            
            dbContext.ChatMessages.RemoveRange(messages);
            dbContext.Sessions.Remove(session);
            
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task PersistSessionAsync(AgentSession session)
    {
        await EnsureAiStateInitializedAsync();

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        JsonElement serializedSession = session.Serialize();
        var historyProvider = session.GetService<DbChatHistoryProvider>();
        var sessionDbKey = historyProvider?.SessionDbKey ?? Guid.NewGuid().ToString("N");

        var existingSession = await dbContext.Sessions.FindAsync(sessionDbKey);

        if (existingSession is not null)
        {
            existingSession.SerializedState = JsonSerializer.Serialize(serializedSession);
            existingSession.UpdatedAt = DateTime.UtcNow;

            // Auto-name if title is empty — use first user message
            if (string.IsNullOrWhiteSpace(existingSession.Title))
            {
                var messages = await dbContext.ChatMessages
                    .Where(m => m.SessionId == sessionDbKey)
                    .OrderBy(m => m.Timestamp)
                    .ToListAsync();

                var deserializeOptions = new JsonSerializerOptions
                {
                    UnknownTypeHandling = JsonUnknownTypeHandling.JsonElement,
                    PropertyNameCaseInsensitive = true
                };

                var firstUserText = messages
                    .Select(m => JsonSerializer.Deserialize<AIMessage>(m.SerializedMessage!, deserializeOptions))
                    .FirstOrDefault(m => m?.Role == ChatRole.User)
                    ?.Text;

                if (!string.IsNullOrWhiteSpace(firstUserText))
                {
                    existingSession.Title = firstUserText.Length > 50
                        ? firstUserText[..47] + "..."
                        : firstUserText;
                }
            }
        }
        else
        {
            existingSession = new ChatSession
            {
                Id = sessionDbKey,
                SerializedState = JsonSerializer.Serialize(serializedSession),
                UserId = aiState.UserId != Guid.Empty ? aiState.UserId : null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            dbContext.Sessions.Add(existingSession);
        }

        await dbContext.SaveChangesAsync();
    }
}


