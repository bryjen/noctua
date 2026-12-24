using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.Logging;
using SmartFinances.Services.Correlation;

namespace SmartFinances.Web.Configuration.Builder.Logging;

/// <summary>
/// Blazor Server circuit handler that logs circuit lifecycle events with correlation context.
/// Each circuit gets a unique CircuitId on creation and is logged when opened/closed.
/// </summary>
public class CorrelationCircuitHandler : CircuitHandler
{
    private readonly IOperationContext _opCtx;
    private readonly ILogger<CorrelationCircuitHandler> _logger;

    public CorrelationCircuitHandler(
        IOperationContext opCtx,
        ILogger<CorrelationCircuitHandler> logger)
    {
        _opCtx = opCtx;
        _logger = logger;
    }

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken ct)
    {
        _logger.LogInformation(
            "Circuit opened. circuit_id={CircuitId}",
            _opCtx.CircuitId);
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken ct)
    {
        _logger.LogInformation(
            "Circuit closed. circuit_id={CircuitId}",
            _opCtx.CircuitId);
        return Task.CompletedTask;
    }
}
