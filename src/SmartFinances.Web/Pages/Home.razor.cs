using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages;

public partial class Home : ComponentBase
{
    [Inject]
    public required NavigationManager NavigationManager { get; set; }
    
    protected override void OnInitialized()
    {
        const bool redirectToDash = true;
        if (redirectToDash)
        {
            NavigationManager.NavigateTo("/dashboard");
        }
        base.OnInitialized();
    }
}
