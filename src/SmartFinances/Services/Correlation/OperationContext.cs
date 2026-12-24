namespace SmartFinances.Services.Correlation;

/// <summary>
/// Provides correlation context for a Blazor Server circuit.
/// CircuitId is immutable and unique per circuit lifetime.
/// OperationStack tracks nested operations and returns a display string like "1abc,Op1 > 2def,Op2 > 3ghi,Op3".
/// Uses AsyncLocal for ambient state so CircuitId and OperationStack survive DI scope boundaries.
/// </summary>
public interface IOperationContext
{
    /// <summary>
    /// Unique identifier for this circuit (8-char GUID suffix). Immutable per circuit lifetime.
    /// </summary>
    string CircuitId { get; }

    /// <summary>
    /// Display string of stacked operations: "id1,Name1 > id2,Name2 > id3,Name3".
    /// Null if no operations active.
    /// </summary>
    string? OperationStack { get; }

    /// <summary>
    /// Begins a new operation and returns an IDisposable scope.
    /// On disposal, this operation is popped from the stack.
    /// Supports nesting: BeginOperation within BeginOperation accumulates on the stack.
    /// </summary>
    IDisposable BeginOperation(string operationName);
}

/// <summary>
/// Implementation of IOperationContext using AsyncLocal for ambient correlation state.
/// This allows CircuitId and OperationStack to survive DI scope creation during logging.
/// Each circuit gets a unique CircuitId on first access; subsequent accesses return the same ID.
/// </summary>
public sealed class OperationContext : IOperationContext
{
    private static readonly AsyncLocal<string> _circuitIdAmbient = new();
    private static readonly AsyncLocal<Stack<OperationInfo>> _operationsAmbient = new();

    public string CircuitId
    {
        get
        {
            // Lazy-initialize CircuitId once per circuit. Subsequent accesses return same ID.
            if (_circuitIdAmbient.Value is null)
            {
                _circuitIdAmbient.Value = Guid.NewGuid().ToString("N")[..8];
            }
            return _circuitIdAmbient.Value;
        }
    }

    public string? OperationStack
    {
        get
        {
            var stack = _operationsAmbient.Value;
            if (stack?.Count == 0 || stack is null)
                return null;

            var reversed = stack.Reverse().ToList();
            return string.Join(" > ", reversed.Select(o => $"{o.Id},{o.Name}"));
        }
    }

    public IDisposable BeginOperation(string operationName)
    {
        // Initialize operation stack on first use
        var stack = _operationsAmbient.Value ??= new();

        // Generate unique 8-char operation ID
        var operationId = Guid.NewGuid().ToString("N")[..8];
        var op = new OperationInfo(operationId, operationName);

        stack.Push(op);
        return new OperationScope(stack);
    }

    private class OperationScope : IDisposable
    {
        private readonly Stack<OperationInfo> _stack;
        private bool _disposed;

        public OperationScope(Stack<OperationInfo> stack)
        {
            _stack = stack;
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            if (_stack.Count > 0)
                _stack.Pop();
        }
    }
}

/// <summary>
/// Represents a single operation in the stack.
/// </summary>
public sealed record OperationInfo(string Id, string Name);
