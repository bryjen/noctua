using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.Shared;

namespace SmartFinances.Web.Layout.Panels;

public partial class SidePanel : ShadcnComponentBase
{
    [Parameter]
    public bool Collapsed { get; set; }

    [Parameter]
    public SidePanelContext Context { get; set; } = null!;

    internal const string DebugId = "debug";
}
