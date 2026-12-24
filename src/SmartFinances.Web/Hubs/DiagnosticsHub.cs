using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

#if DEBUG
using SmartFinances.Web.Services.Diagnostics;
#endif

namespace SmartFinances.Web.Hubs;

#if DEBUG
[Authorize]
public class DiagnosticsHub : Hub
{
    private readonly ILogCapture _logCapture;

    public DiagnosticsHub(ILogCapture logCapture)
    {
        _logCapture = logCapture;
    }

    public async Task SubscribeToOperationAsync(string operationId, CancellationToken ct)
    {
        try
        {
            // Stream logs for this operation to the caller
            await foreach (var entry in _logCapture.StreamLogsAsync(operationId, ct))
            {
                await Clients.Caller.SendAsync("LogEntry", entry, cancellationToken: ct);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected or unsubscribed - normal
        }
        catch (Exception ex)
        {
            // Log the error, but don't crash
            await Clients.Caller.SendAsync("LogError", $"Failed to stream logs: {ex.Message}", cancellationToken: ct);
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        // Cleanup on disconnect
        await base.OnDisconnectedAsync(exception);
    }
}
#endif
