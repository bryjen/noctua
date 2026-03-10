namespace SmartFinances.Web.Components.Snackbar;

public interface ISnackbar
{
    SnackbarConfiguration Configuration { get; }
    IReadOnlyList<SnackbarToast> ShownToasts { get; }

    event Action? OnChange;

    SnackbarToast Add(string message, SnackbarSeverity severity = SnackbarSeverity.Normal, Action<SnackbarOptions>? configure = null, string? key = null);
    void Remove(Guid id);
    void Clear();
}
