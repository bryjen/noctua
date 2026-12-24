using System.Diagnostics;

namespace SmartFinances.Web.Services.Diagnostics;

/// <summary>
/// Static helper class for managing operation context via AsyncLocal.
/// Tracks the current operation ID so that loggers know which operation log entries belong to.
/// Uses AsyncLocal to ensure proper context propagation across async/await boundaries.
/// Only functional in DEBUG builds; in Release builds, properties return null.
/// </summary>
public static class LogScope
{
    // Store current operation ID using AsyncLocal (survives async context switches)
    private static readonly AsyncLocal<OperationContext?> _context = new();

    public record OperationContext(string OperationId, string OperationType);

    // Get current operation ID (null if not in scope, or in Release builds)
    public static string? Current
    {
        get
        {
#if DEBUG
            return _context.Value?.OperationId;
#else
            return null;
#endif
        }
    }

    // Get current operation type (null if not in scope, or in Release builds)
    public static string? CurrentType
    {
        get
        {
#if DEBUG
            return _context.Value?.OperationType;
#else
            return null;
#endif
        }
    }

    /// <summary>
    /// Push new operation scope; returns disposable to pop on exit.
    /// Supports nested scopes by automatically saving and restoring previous context.
    /// </summary>
    /// <param name="operationId">Unique identifier for this operation</param>
    /// <param name="operationType">Type of operation (defaults to "General")</param>
    /// <returns>Disposable token that restores previous context when disposed</returns>
    public static IDisposable Push(string operationId, string operationType = "General")
    {
#if DEBUG
        // Save previous context (in case of nested scopes)
        var previous = _context.Value;
        
        // Set new context
        _context.Value = new OperationContext(operationId, operationType);
        
        // Return disposable that restores previous context
        return new ScopeToken(previous, _context);
#else
        // In Release builds, return no-op disposable
        return new NoOpDisposable();
#endif
    }

    // Private disposable helper for restoring scope on exit
    private class ScopeToken : IDisposable
    {
        private readonly OperationContext? _previous;
        private readonly AsyncLocal<OperationContext?> _context;
        private bool _disposed = false;

        public ScopeToken(OperationContext? previous, AsyncLocal<OperationContext?> context)
        {
            _previous = previous;
            _context = context;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _context.Value = _previous;
                _disposed = true;
            }
        }
    }

    // No-op disposable for Release builds
    private class NoOpDisposable : IDisposable
    {
        public void Dispose() { }
    }
}

