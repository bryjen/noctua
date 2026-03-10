namespace SmartFinances.Web.Components.Snackbar;

public sealed class SnackbarToast
{
    public required Guid Id { get; init; }
    public required string Message { get; init; }
    public required string Key { get; init; }
    public required SnackbarSeverity Severity { get; init; }
    public required SnackbarOptions Options { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    public bool IsVisible { get; set; }
    public bool IsClosing { get; set; }
}
