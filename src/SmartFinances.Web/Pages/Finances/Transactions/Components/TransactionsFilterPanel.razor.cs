using Microsoft.AspNetCore.Components;
using SmartFinances.Models;
using SmartFinances.Web.Pages.Finances.Transactions.Models;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components;

public partial class TransactionsFilterPanel : ComponentBase
{
    [Parameter] public string ActiveTab { get; set; } = "transactions";
    [Parameter] public EventCallback<string> OnTabChanged { get; set; }

    [Parameter] public IReadOnlyList<string> VisibleColumns { get; set; } = new List<string>();
    [Parameter] public EventCallback<List<string>> VisibleColumnsChanged { get; set; }
    [Parameter] public IEnumerable<ShadcnBlazor.Components.Select.SelectOption<string>> ColumnOptions { get; set; } = new List<ShadcnBlazor.Components.Select.SelectOption<string>>();

    [Parameter] public TransactionFilterState FilterState { get; set; } = new();
    [Parameter] public EventCallback<TransactionFilterState> FilterStateChanged { get; set; }

    [Parameter] public List<CategoryNode> CategoryTreeNodes { get; set; } = new();

    private const string AccordionTriggerClass = "pt-1 pb-2 font-bold cursor-pointer text-muted-foreground hover:text-foreground hover:no-underline";
    
    private const string InputClass =
        "h-9 w-full rounded-md border border-border bg-background px-3 text-sm text-foreground " +
        "placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring";
    
    private string GetTabTriggerClass(string tab)
    {
        var baseClass = "inline-flex w-full items-center justify-center px-3 py-1.5 text-sm font-medium transition-all";
        return ActiveTab == tab
            ? $"{baseClass} bg-background text-foreground shadow-sm"
            : $"{baseClass} text-muted-foreground hover:text-foreground";
    }
}
