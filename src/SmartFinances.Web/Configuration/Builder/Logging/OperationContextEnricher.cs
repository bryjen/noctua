using Microsoft.Extensions.Logging;
using Serilog.Core;
using Serilog.Events;
using SmartFinances.Services.Correlation;

namespace SmartFinances.Web.Configuration.Builder.Logging;

/// <summary>
/// Serilog enricher that injects correlation context from IOperationContext into every log event.
/// Resolves IOperationContext at log time to ensure current operation context is captured.
/// Gracefully handles missing or failed resolution by continuing.
/// Logger parameter is optional (may be null during host startup).
/// </summary>
public class OperationContextEnricher : ILogEventEnricher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<OperationContextEnricher>? _logger;

    public OperationContextEnricher(IServiceProvider serviceProvider, ILogger<OperationContextEnricher>? logger = null)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory factory)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var opCtx = scope.ServiceProvider.GetService<IOperationContext>();
            
            if (opCtx is null)
            {
                _logger?.LogWarning("OperationContextEnricher: IOperationContext not available");
                return;
            }

            // Always add CircuitId
            logEvent.AddOrUpdateProperty(
                factory.CreateProperty("CircuitId", opCtx.CircuitId));

            // Add OperationStack only if present
            if (!string.IsNullOrEmpty(opCtx.OperationStack))
            {
                logEvent.AddOrUpdateProperty(
                    factory.CreateProperty("OperationStack", opCtx.OperationStack));
            }
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "OperationContextEnricher failed to enrich log event");
        }
    }
}
