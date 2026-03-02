using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Settings;

public class IntegrationsBase : ComponentBase
{
    protected string Provider      { get; set; } = "claude";
    protected string ApiKey        { get; set; } = string.Empty;
    protected string Model         { get; set; } = string.Empty;
    protected bool   AutoEnrichment { get; set; } = true;
    protected bool   ShowApiKey    { get; set; } = false;
    protected string ConnectionStatus { get; set; } = "unconfigured"; // unconfigured | valid | invalid

    protected string ConnectionDotClass => ConnectionStatus switch
    {
        "valid"   => "bg-green-500",
        "invalid" => "bg-red-500",
        _         => "bg-muted-foreground",
    };

    protected string ConnectionStatusLabel => ConnectionStatus switch
    {
        "valid"   => "Connected",
        "invalid" => "Connection failed",
        _         => "Not configured",
    };
}
