namespace SmartFinances.Web.Configuration;

public class LayoutState
{
    public bool LeftCollapsed  { get; set; } = false;
    public bool RightCollapsed { get; set; } = true;

    public event Action? OnChange;
    public void NotifyChanged() => OnChange?.Invoke();
}
