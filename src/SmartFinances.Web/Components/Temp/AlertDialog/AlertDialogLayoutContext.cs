namespace SmartFinances.Web.Components.Temp.AlertDialog;

/// <summary>
/// Context for tracking AlertDialog layout state (media presence, size, etc).
/// </summary>
public class AlertDialogLayoutContext
{
    /// <summary>Whether AlertDialogMedia is present in the dialog.</summary>
    public bool HasMedia { get; set; }

    /// <summary>Size of the alert dialog.</summary>
    public AlertDialogSize Size { get; set; } = AlertDialogSize.Default;
}
