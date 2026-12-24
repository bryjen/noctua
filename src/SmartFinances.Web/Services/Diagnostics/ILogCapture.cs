namespace SmartFinances.Web.Services.Diagnostics;

/// <summary>
/// Interface for capturing and streaming operation logs.
/// </summary>
public interface ILogCapture
{
    /// <summary>
    /// Begin capturing logs for an operation.
    /// </summary>
    void BeginOperation(string operationId, string operationType = "General");

    /// <summary>
    /// Mark an operation as complete.
    /// </summary>
    void EndOperation(string operationId);

    /// <summary>
    /// Add a log entry for an operation.
    /// </summary>
    void AddEntry(string operationId, string level, string message, Exception? ex = null);

    /// <summary>
    /// Get recent logs for an operation (up to maxCount entries).
    /// </summary>
    IEnumerable<LogEntry> GetRecentLogs(string operationId, int maxCount = 500);

    /// <summary>
    /// Stream logs as they are added to an operation.
    /// </summary>
    IAsyncEnumerable<LogEntry> StreamLogsAsync(string operationId, CancellationToken ct);
}

/// <summary>
/// Represents a single log entry.
/// </summary>
public record LogEntry(
    string OperationId,
    string Level,
    string Message,
    DateTime Timestamp,
    string? Exception);
