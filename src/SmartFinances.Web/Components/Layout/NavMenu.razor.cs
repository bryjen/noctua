using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Components.Layout;

public partial class NavMenu : ShadcnComponentBase, IDisposable
{
    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter]
    public bool Collapsed { get; set; } = false;
    [Parameter]
    public EventCallback OnToggle { get; set; }
    [Parameter]
    public bool HideToggleButton { get; set; } = false;

    protected override void OnInitialized()
    {
        Navigation.LocationChanged += OnLocationChanged;
    }

    private void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
    }
    
    private static string NavButtonClass => string.Join(" ", [
        "flex items-center w-full p-2 transition-all duration-200 ease-in-out bg-card cursor-pointer",
        "text-foreground rounded-md gap-2 no-underline",
    ]);

    protected string GetNavButtonClass(string? path = null, bool prefixMatch = false)
    {
        var isActive = false;
        if (path != null)
        {
            var currentPath = Navigation.ToAbsoluteUri(Navigation.Uri).AbsolutePath;
            isActive = prefixMatch
                ? currentPath.StartsWith(path, StringComparison.OrdinalIgnoreCase)
                : currentPath.Equals(path, StringComparison.OrdinalIgnoreCase);
        }

        var baseClass = Collapsed
            ? "flex items-center justify-center w-full p-2 transition-all duration-200 ease-in-out bg-card cursor-pointer text-foreground rounded-md no-underline"
            : NavButtonClass;

        return isActive 
            ? MergeCss(baseClass, "bg-primary/50 text-white") 
            : baseClass;
    }
}
