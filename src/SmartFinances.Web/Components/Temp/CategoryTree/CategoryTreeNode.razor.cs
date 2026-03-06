namespace SmartFinances.Web.Components.Temp.CategoryTree;

using Microsoft.AspNetCore.Components;
using SmartFinances.Web.Models;

public partial class CategoryTreeNode : ComponentBase
{
    [CascadingParameter]
    public CategoryTree Tree { get; set; } = null!;

    [Parameter]
    public CategoryNode Node { get; set; } = null!;

    private string CheckboxClass =>
        "peer flex items-center justify-center p-0 size-4 shrink-0 rounded-[4px] border border-input " +
        "bg-input/30 shadow-xs transition-all duration-200 outline-none focus-visible:ring-[3px] " +
        "focus-visible:border-ring focus-visible:ring-ring/50 " +
        (Node.IsChecked == true
            ? "bg-primary data-[state=checked]:bg-primary data-[state=checked]:text-primary-foreground border-primary text-primary-foreground"
            : Node.IsChecked == null
            ? "bg-muted border-muted text-foreground"
            : "");


    private string AriaChecked => Node.IsChecked == true ? "true" :
                                   Node.IsChecked == null ? "mixed" : "false";

    private string ChevronClass => $"inline-flex items-center justify-center w-4 h-4 transition-transform {(Node.IsExpanded ? "rotate-90" : "")}";

    private string LabelClass => Node.Children.Count > 0 && Node.IsExpanded
        ? "text-primary font-medium"
        : "text-foreground";
}
