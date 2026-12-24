using System.Collections.Concurrent;
using System.Diagnostics;

namespace SmartFinances.Web.Services.Diagnostics;

/// <summary>
/// In-memory implementation of ILogCapture for diagnostic logging in DEBUG builds.
/// Maintains circular buffers per operation with automatic TTL-based cleanup.
/// </summary>
#if DEBUG
public class InMemoryLogCapture : ILogCapture, IDisposable
#else
/// <summary>
/// Stub implementation for non-DEBUG builds.
/// </summary>
public class InMemoryLogCapture : ILogCapture, IDisposable
#endif
{
    private const int MaxEntriesPerOperation = 500;
    private const int CleanupIntervalMs = 30_000; // 30 seconds
    private const int EntryTtlMs = 120_000; // 2 minutes
    private const int StreamPollIntervalMs = 100; // 100ms poll interval

#if DEBUG
    private readonly ConcurrentDictionary<string, OperationBuffer> _buffers = new();
    private readonly Timer? _cleanupTimer;
    private readonly object _syncLock = new();
    private bool _disposed;
#endif

#if DEBUG
    public InMemoryLogCapture()
    {
        // Start background cleanup timer
        _cleanupTimer = new Timer(CleanupExpiredEntries, null, CleanupIntervalMs, CleanupIntervalMs);
    }

    public void BeginOperation(string operationId, string operationType = "General")
    {
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("Operation ID cannot be null or empty.", nameof(operationId));

        _buffers.TryAdd(operationId, new OperationBuffer(operationType));
    }

    public void EndOperation(string operationId)
    {
        if (_buffers.TryGetValue(operationId, out var buffer))
        {
            buffer.IsComplete = true;
        }
    }

    public void AddEntry(string operationId, string level, string message, Exception? ex = null)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            return;

        if (!_buffers.TryGetValue(operationId, out var buffer))
            return;

        var entry = new LogEntry(
            operationId,
            level,
            message,
            DateTime.UtcNow,
            ex?.ToString());

        lock (_syncLock)
        {
            buffer.Entries.Enqueue(entry);

            // Maintain circular buffer: remove oldest if exceeds max
            while (buffer.Entries.Count > MaxEntriesPerOperation)
            {
                buffer.Entries.TryDequeue(out _);
            }
        }
    }

    public IEnumerable<LogEntry> GetRecentLogs(string operationId, int maxCount = 500)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            return Enumerable.Empty<LogEntry>();

        if (!_buffers.TryGetValue(operationId, out var buffer))
            return Enumerable.Empty<LogEntry>();

        lock (_syncLock)
        {
            // Return last maxCount entries in chronological order
            return buffer.Entries
                .Skip(Math.Max(0, buffer.Entries.Count - maxCount))
                .ToList();
        }
    }

    public async IAsyncEnumerable<LogEntry> StreamLogsAsync(
        string operationId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(operationId))
            yield break;

        if (!_buffers.TryGetValue(operationId, out var buffer))
            yield break;

        int lastYieldedIndex = 0;

        while (!ct.IsCancellationRequested)
        {
            int currentCount;
            List<LogEntry> entriesToYield;

            lock (_syncLock)
            {
                currentCount = buffer.Entries.Count;
                if (currentCount > lastYieldedIndex)
                {
                    // Get entries from lastYieldedIndex to end
                    entriesToYield = buffer.Entries
                        .Skip(lastYieldedIndex)
                        .ToList();

                    lastYieldedIndex = currentCount;
                }
                else
                {
                    entriesToYield = [];
                }
            }

            // Yield new entries
            foreach (var entry in entriesToYield)
            {
                yield return entry;
            }

            // If operation is complete and no more entries, exit
            if (buffer.IsComplete && lastYieldedIndex >= buffer.Entries.Count)
                break;

            // Poll every 100ms for new entries
            try
            {
                await Task.Delay(StreamPollIntervalMs, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private void CleanupExpiredEntries(object? state)
    {
        var now = DateTime.UtcNow;
        var expiredOperations = new List<string>();

        foreach (var kvp in _buffers)
        {
            var buffer = kvp.Value;

            lock (_syncLock)
            {
                // Remove entries older than TTL
                while (buffer.Entries.Count > 0 &&
                       buffer.Entries.TryPeek(out var oldest) &&
                       (now - oldest.Timestamp).TotalMilliseconds > EntryTtlMs)
                {
                    buffer.Entries.TryDequeue(out _);
                }

                // Mark operation for removal if complete and empty
                if (buffer.IsComplete && buffer.Entries.Count == 0)
                {
                    expiredOperations.Add(kvp.Key);
                }
            }
        }

        // Remove completed and empty operations
        foreach (var opId in expiredOperations)
        {
            _buffers.TryRemove(opId, out _);
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _cleanupTimer?.Dispose();
        _disposed = true;
    }
#else
    public InMemoryLogCapture() { }
    public void BeginOperation(string operationId, string operationType = "General") { }
    public void EndOperation(string operationId) { }
    public void AddEntry(string operationId, string level, string message, Exception? ex = null) { }
    public IEnumerable<LogEntry> GetRecentLogs(string operationId, int maxCount = 500) => Enumerable.Empty<LogEntry>();
    public async IAsyncEnumerable<LogEntry> StreamLogsAsync(string operationId, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct) { yield break; }
    public void Dispose() { }
#endif

    /// <summary>
    /// Internal buffer storage for a single operation.
    /// </summary>
    private class OperationBuffer
    {
        public string OperationType { get; }
        public Queue<LogEntry> Entries { get; } = new();
        public bool IsComplete { get; set; }

        public OperationBuffer(string operationType)
        {
            OperationType = operationType;
        }
    }
}
