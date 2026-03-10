namespace SmartFinances.Web.Components.Snackbar;

public sealed class SnackbarConfiguration
{
    public int MaxDisplayedToasts { get; set; } = 5;
    public bool PreventDuplicates { get; set; }
    public SnackbarPosition Position { get; set; } = SnackbarPosition.TopCenter;
    public SnackbarVariant SnackbarVariant { get; set; } = SnackbarVariant.Filled;
    public int ShowTransitionDuration { get; set; } = 250;
    public int VisibleStateDuration { get; set; } = 3200;
    public int HideTransitionDuration { get; set; } = 220;
    public bool ShowCloseIcon { get; set; } = true;
    public bool RequireInteraction { get; set; }
}
