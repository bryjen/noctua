namespace SmartFinances.Web.Layout;

public class LayoutState
{
    public bool LeftCollapsed { get; set; } = false;
    public bool RightCollapsed { get; set; } = true;
    public ActivityTab ActiveTab { get; set; } = ActivityTab.Home;

    public event Action? OnChange;
    public void NotifyChanged() => OnChange?.Invoke();
}
