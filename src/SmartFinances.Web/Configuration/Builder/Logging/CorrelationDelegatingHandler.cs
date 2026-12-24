using SmartFinances.Services.Correlation;

namespace SmartFinances.Web.Configuration.Builder.Logging;

/// <summary>
/// HTTP message handler that propagates correlation context via request headers.
/// Adds X-Circuit-ID header (always) and X-Operation-ID header (when an operation is active).
/// Enables downstream services to receive and log correlation context.
/// </summary>
public class CorrelationDelegatingHandler : DelegatingHandler
{
    private readonly IOperationContext _opCtx;

    public CorrelationDelegatingHandler(IOperationContext opCtx)
    {
        _opCtx = opCtx;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        // Always propagate circuit ID
        request.Headers.Add("X-Circuit-ID", _opCtx.CircuitId);

        // Propagate operation stack only if an operation is active
        if (!string.IsNullOrEmpty(_opCtx.OperationStack))
        {
            request.Headers.Add("X-Operation-ID", _opCtx.OperationStack);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
