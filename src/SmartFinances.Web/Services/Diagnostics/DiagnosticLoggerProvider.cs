using Microsoft.Extensions.Logging;

namespace SmartFinances.Web.Services.Diagnostics;

/// <summary>
/// Custom ILoggerProvider that intercepts .NET logs and routes them through ILogCapture.
/// Only active in DEBUG builds. Logs are only captured when within an active operation scope.
/// </summary>
public class DiagnosticLoggerProvider : ILoggerProvider
{
    private readonly ILogCapture _logCapture;

    public DiagnosticLoggerProvider(ILogCapture logCapture)
    {
        _logCapture = logCapture;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new DiagnosticLogger(_logCapture, categoryName);
    }

    public void Dispose()
    {
        // No-op: ILogCapture doesn't require cleanup
    }

    /// <summary>
    /// Inner logger implementation that captures logs for the current operation scope.
    /// </summary>
    private class DiagnosticLogger : ILogger
    {
        private readonly ILogCapture _logCapture;
        private readonly string _categoryName;

        public DiagnosticLogger(ILogCapture logCapture, string categoryName)
        {
            _logCapture = logCapture;
            _categoryName = categoryName;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            // Not needed for our use case
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            // Only log if we're in an operation scope
            return LogScope.Current != null;
        }

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            // Skip if disabled or no active scope
            if (!IsEnabled(logLevel) || LogScope.Current == null)
                return;

            // Format the log message
            var message = formatter(state, exception);

            // Send to ILogCapture with operation ID from current scope
            _logCapture.AddEntry(
                LogScope.Current,
                logLevel.ToString(),
                $"[{_categoryName}] {message}",
                exception);
        }
    }
}
