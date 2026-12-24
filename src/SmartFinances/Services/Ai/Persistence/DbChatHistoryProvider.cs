using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using SmartFinances.Data;
using SmartFinances.Models.Chat;

using AIMessage = Microsoft.Extensions.AI.ChatMessage;
using DbChatMessage = SmartFinances.Models.Chat.ChatMessage;

#pragma warning disable MEAI001

namespace SmartFinances.Services.Ai.Persistence;

public sealed class DbChatHistoryProvider : ChatHistoryProvider
{
    private readonly IServiceScopeFactory _serviceScopeFactory;

    public DbChatHistoryProvider(IServiceScopeFactory serviceScopeFactory, JsonElement serializedState)
    {
        _serviceScopeFactory = serviceScopeFactory ?? throw new ArgumentNullException(nameof(serviceScopeFactory));

        if (serializedState.ValueKind is JsonValueKind.String)
        {
            SessionDbKey = serializedState.Deserialize<string>();
        }
    }

    public string? SessionDbKey { get; private set; }

    public override async ValueTask<IEnumerable<AIMessage>> InvokingAsync(
        InvokingContext context, CancellationToken cancellationToken = default)
    {
        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var records = await dbContext.ChatMessages
            .Where(x => x.SessionId == SessionDbKey)
            .OrderByDescending(x => x.Timestamp)
            .Take(50)
            .ToListAsync(cancellationToken);

        records.Reverse();
        var messages = records
            .ConvertAll(x => JsonSerializer.Deserialize<AIMessage>(x.SerializedMessage!)!);
        return messages;
    }

    public override async ValueTask InvokedAsync(
        InvokedContext context, CancellationToken cancellationToken = default)
    {
        if (context.InvokeException is not null)
            return;

        SessionDbKey ??= Guid.NewGuid().ToString("N");

        using var scope = _serviceScopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Persist all messages including tool-related content for complete auditability.
        // Display filtering happens at the UI layer via debug flags.
        var persistableMessages = context.RequestMessages
            .Concat(context.AIContextProviderMessages ?? [])
            .Concat(context.ResponseMessages ?? [])
            .ToList();

        var serializeOptions = new JsonSerializerOptions
        {
            UnknownTypeHandling = JsonUnknownTypeHandling.JsonElement,
            PropertyNameCaseInsensitive = true
        };

        foreach (var message in persistableMessages)
        {
            var messageId = message.MessageId ?? Guid.NewGuid().ToString("N");

            var key = SessionDbKey + messageId;
            var existing = await dbContext.ChatMessages.FindAsync([key], cancellationToken);

            if (existing is not null)
            {
                existing.Timestamp = DateTime.UtcNow;
                existing.SerializedMessage = JsonSerializer.Serialize(message, serializeOptions);
                existing.MessageText = message.Text;
            }
            else
            {
                dbContext.ChatMessages.Add(new DbChatMessage
                {
                    Key = key,
                    Timestamp = DateTime.UtcNow,
                    SessionId = SessionDbKey,
                    SerializedMessage = JsonSerializer.Serialize(message, serializeOptions),
                    MessageText = message.Text
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public override JsonElement Serialize(JsonSerializerOptions? jsonSerializerOptions = null) =>
        JsonSerializer.SerializeToElement(SessionDbKey);
}


