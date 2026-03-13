using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models.Ai;
using SmartFinances.Web.Models.EfCore.Ai;
using SmartFinances.Web.Services.User.Context;

namespace SmartFinances.Web.Services.Ai.Persistence;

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

    public async Task<List<SessionEntity>> GetSessionsAsync()
    {
        await EnsureAiStateInitializedAsync();


        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await dbContext.Sessions
            .OrderByDescending(s => s.UpdatedAt)
            .ToListAsync();
    }

    public async Task<List<ChatMessage>> GetSessionHistoryAsync(string sessionId)
    {
        await EnsureAiStateInitializedAsync();

        using var scope = serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var messages = await dbContext.ChatMessages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.Timestamp)
            .ToListAsync();

        return messages
            .Select(m => JsonSerializer.Deserialize<ChatMessage>(m.SerializedMessage!))
            .Where(m => m is not null)
            .Cast<ChatMessage>()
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

            // Auto-name if title is empty
            if (string.IsNullOrWhiteSpace(existingSession.Title))
            {
                var firstMessage = await dbContext.ChatMessages
                    .Where(m => m.SessionId == sessionDbKey)
                    .OrderBy(m => m.Timestamp)
                    .FirstOrDefaultAsync();

                if (firstMessage != null && !string.IsNullOrWhiteSpace(firstMessage.MessageText))
                {
                    existingSession.Title = firstMessage.MessageText.Length > 50 
                        ? firstMessage.MessageText[..47] + "..." 
                        : firstMessage.MessageText;
                }
            }
        }
        else
        {
            existingSession = new SessionEntity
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
