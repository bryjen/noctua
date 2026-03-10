using ShadcnBlazor.Components.Sheet.Models;

namespace SmartFinances.Web.Pages.Dashboard.Debug;

public sealed class SheetDemoPayload
{
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public SheetSide Side { get; init; } = SheetSide.Right;
    public string SizeName { get; init; } = string.Empty;
    public string SizeValue { get; init; } = string.Empty;
}
