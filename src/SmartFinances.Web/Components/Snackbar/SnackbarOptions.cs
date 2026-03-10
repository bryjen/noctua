namespace SmartFinances.Web.Components.Snackbar;

public sealed class SnackbarOptions
{
    public SnackbarVariant SnackbarVariant { get; set; }
    public SnackbarPosition Position { get; set; }
    public int ShowTransitionDuration { get; set; }
    public int VisibleStateDuration { get; set; }
    public int HideTransitionDuration { get; set; }
    public bool ShowCloseIcon { get; set; }
    public bool RequireInteraction { get; set; }

    public string? ActionLabel { get; set; }
    public Func<Task>? Action { get; set; }
    public bool CloseAfterAction { get; set; } = true;

    public static SnackbarOptions FromConfiguration(SnackbarConfiguration configuration)
    {
        return new SnackbarOptions
        {
            SnackbarVariant = configuration.SnackbarVariant,
            Position = configuration.Position,
            ShowTransitionDuration = configuration.ShowTransitionDuration,
            VisibleStateDuration = configuration.VisibleStateDuration,
            HideTransitionDuration = configuration.HideTransitionDuration,
            ShowCloseIcon = configuration.ShowCloseIcon,
            RequireInteraction = configuration.RequireInteraction
        };
    }
}
