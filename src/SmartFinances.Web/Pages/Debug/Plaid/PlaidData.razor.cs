using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Data;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Web.Pages.Debug.Plaid;

using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Models.Enums.Plaid;
using SmartFinances.Models.Enums.Shared;

public partial class PlaidData
{
    [Inject] private AppDbContext Db { get; set; } = null!;

    private DataTable<Transaction>? _tableRef;
    private bool _showEnriched;

    private async Task OnEnrichedToggled(bool value)
    {
        _showEnriched = value;
        if (_tableRef is not null)
            await _tableRef.ResetAsync();
        StateHasChanged();
    }

    private async Task<DataTableResult<Transaction>> FetchAsync(DataTableRequest req)
    {
        var query = Db.Transactions.AsNoTracking();
        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .Skip(req.Page * req.PageSize)
            .Take(req.PageSize)
            .ToListAsync();

        return new DataTableResult<Transaction>(items, total);
    }
}


