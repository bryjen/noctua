using Microsoft.AspNetCore.Components;
using Microsoft.EntityFrameworkCore;
using ShadcnBlazor.Components.DataTable;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Pages.Dashboard.Debug;

public partial class PlaidData
{
    [Inject] private AppDbContext Db { get; set; } = null!;

    private DataTable<Transaction>? _tableRef;
    private bool _showEnriched;
    private Dictionary<int, TransactionEnrichment> _enrichments = new();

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

        if (_showEnriched && items.Count > 0)
        {
            var ids = items.Select(t => t.Id).ToList();
            _enrichments = await Db.TransactionEnrichments
                .AsNoTracking()
                .Where(e => ids.Contains(e.TransactionId))
                .ToDictionaryAsync(e => e.TransactionId);
        }
        else
        {
            _enrichments = new();
        }

        return new DataTableResult<Transaction>(items, total);
    }

    private TransactionEnrichment? GetEnrichment(int transactionId)
        => _enrichments.GetValueOrDefault(transactionId);
}
