using SmartFinances.Web.Models.Ai;
using SmartFinances.Web.Services.Ai.Persistence;

namespace SmartFinances.Web.Services.Ai;

/// <summary>
/// A concrete ResponseWriter for persistence logic.
/// </summary>
public class PersistenceResponseWriter(MessageFormatter formatter) : ResponseWriter(formatter)
{
    protected override Task WriteRawAsync(string text, CancellationToken cancellationToken) => Task.CompletedTask;

    protected override Task WriteCoreAsync(FormattedContent content, CancellationToken cancellationToken) => Task.CompletedTask;

    protected override Task CompleteCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
