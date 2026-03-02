using Microsoft.AspNetCore.Components;

namespace SmartFinances.Web.Pages.Settings;

public class GeneralBase : ComponentBase
{
    protected string AccentColor { get; set; } = "zinc";
    protected string FontSize    { get; set; } = "default";
    protected string Currency    { get; set; } = "CAD";
    protected string DateFormat  { get; set; } = "MM/DD/YYYY";

    protected static readonly (string Name, string Hex)[] AccentColors =
    [
        ("zinc",   "#71717a"),
        ("blue",   "#3b82f6"),
        ("violet", "#8b5cf6"),
        ("rose",   "#f43f5e"),
        ("orange", "#f97316"),
        ("green",  "#22c55e"),
    ];
}
