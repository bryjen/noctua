using Microsoft.AspNetCore.Components;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Services.Transactions;

namespace SmartFinances.Web.Pages.Finances.Transactions.Components;

public partial class DailyAggregatesDataTable : ComponentBase
{
    private DataTable<DailyAggregate> _tableRef = null!;
    
    [Parameter] public Func<DataTableRequest, Task<DataTableResult<DailyAggregate>>> DataProvider { get; set; } = null!;
    [Parameter] public bool IsLoading { get; set; }
    [Parameter] public EventCallback OnToggleFilters { get; set; }
    [Parameter] public bool FiltersVisible { get; set; }
}
