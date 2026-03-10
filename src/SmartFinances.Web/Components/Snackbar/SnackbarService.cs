namespace SmartFinances.Web.Components.Snackbar;

public sealed class SnackbarService : ISnackbar
{
    private readonly List<SnackbarToast> _toasts = [];
    private readonly Dictionary<Guid, CancellationTokenSource> _dismissTokens = [];
    private readonly object _gate = new();

    public SnackbarConfiguration Configuration { get; } = new();

    public IReadOnlyList<SnackbarToast> ShownToasts
    {
        get
        {
            lock (_gate)
            {
                return _toasts.ToList();
            }
        }
    }

    public event Action? OnChange;

    public SnackbarToast Add(string message, SnackbarSeverity severity = SnackbarSeverity.Normal, Action<SnackbarOptions>? configure = null, string? key = null)
    {
        var options = SnackbarOptions.FromConfiguration(Configuration);
        configure?.Invoke(options);

        var toast = new SnackbarToast
        {
            Id = Guid.NewGuid(),
            Message = message,
            Key = key ?? Guid.NewGuid().ToString("N"),
            Severity = severity,
            Options = options,
            CreatedAt = DateTimeOffset.UtcNow,
            IsVisible = false,
            IsClosing = false
        };

        lock (_gate)
        {
            if (Configuration.PreventDuplicates && _toasts.Any(item => item.Key == toast.Key))
            {
                return _toasts.First(item => item.Key == toast.Key);
            }

            _toasts.Add(toast);

            if (_toasts.Count > Configuration.MaxDisplayedToasts)
            {
                var overflowCount = _toasts.Count - Configuration.MaxDisplayedToasts;
                var toRemove = _toasts
                    .OrderBy(item => item.CreatedAt)
                    .Take(overflowCount)
                    .Select(item => item.Id)
                    .ToList();

                foreach (var id in toRemove)
                {
                    RemoveInternal(id);
                }
            }

            if (!toast.Options.RequireInteraction && toast.Options.VisibleStateDuration > 0)
            {
                var cts = new CancellationTokenSource();
                _dismissTokens[toast.Id] = cts;
                _ = AutoDismissAsync(toast.Id, toast.Options.VisibleStateDuration, cts.Token);
            }
        }

        RaiseChanged();
        _ = MakeVisibleAsync(toast.Id);
        return toast;
    }

    public void Remove(Guid id)
    {
        BeginClose(id);
    }

    public void Clear()
    {
        lock (_gate)
        {
            foreach (var cts in _dismissTokens.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }

            _dismissTokens.Clear();
            _toasts.Clear();
        }

        RaiseChanged();
    }

    private async Task MakeVisibleAsync(Guid id)
    {
        await Task.Delay(16);

        lock (_gate)
        {
            var toast = _toasts.FirstOrDefault(item => item.Id == id);
            if (toast is null || toast.IsClosing)
            {
                return;
            }

            toast.IsVisible = true;
        }

        RaiseChanged();
    }

    private async Task AutoDismissAsync(Guid id, int delayMs, CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(delayMs, cancellationToken);
            BeginClose(id);
        }
        catch (TaskCanceledException)
        {
            // Ignore canceled auto-dismiss tasks when toasts are removed manually.
        }
    }

    private void BeginClose(Guid id)
    {
        var hideDelay = 0;

        lock (_gate)
        {
            var toast = _toasts.FirstOrDefault(item => item.Id == id);
            if (toast is null || toast.IsClosing)
            {
                return;
            }

            toast.IsClosing = true;
            toast.IsVisible = false;
            hideDelay = toast.Options.HideTransitionDuration;

            if (_dismissTokens.Remove(id, out var cts))
            {
                cts.Cancel();
                cts.Dispose();
            }
        }

        RaiseChanged();
        _ = FinalizeCloseAsync(id, hideDelay);
    }

    private async Task FinalizeCloseAsync(Guid id, int delayMs)
    {
        if (delayMs > 0)
        {
            await Task.Delay(delayMs);
        }

        lock (_gate)
        {
            RemoveInternal(id);
        }

        RaiseChanged();
    }

    private void RemoveInternal(Guid id)
    {
        var index = _toasts.FindIndex(item => item.Id == id);
        if (index < 0)
        {
            return;
        }

        _toasts.RemoveAt(index);

        if (_dismissTokens.Remove(id, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void RaiseChanged() => OnChange?.Invoke();
}
