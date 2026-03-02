using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SmartFinances.Web.Models;
using SmartFinances.Web.Services;

namespace SmartFinances.Web.Pages.Core.Transactions;

public partial class Overview : ComponentBase
{
    private const int LazyLoadBatchSize = 50;

    [Inject]
    private TransactionService TransactionService { get; set; } = null!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    protected const string InputClass =
        "h-9 w-full rounded-md border border-border bg-background px-3 text-sm text-foreground " +
        "placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring";

    protected List<Transaction> Transactions { get; set; } = [];
    protected string SearchQuery { get; set; } = string.Empty;
    protected bool IsTableLoading { get; set; }
    protected bool IsLoadMoreLoading { get; set; }
    protected int TotalCount { get; set; }

    private string LastAppliedSearch { get; set; } = string.Empty;

    protected bool HasMoreTransactions => Transactions.Count < TotalCount;

    protected decimal TotalSpending { get; set; }
    protected decimal TotalIncome { get; set; }
    protected decimal NetSavings => TotalIncome - TotalSpending;

    protected override async Task OnInitializedAsync()
    {
        await RefreshTotalsAsync();
        await ResetAndLoadFirstPageAsync();
    }

    protected IBrowserFile? ImportFile { get; set; }
    protected bool IsDragOver { get; set; }
    protected string ImportFileSize => ImportFile is null ? "" :
        ImportFile.Size < 1024 ? $"{ImportFile.Size} B" :
        ImportFile.Size < 1048576 ? $"{ImportFile.Size / 1024.0:F1} KB" :
        $"{ImportFile.Size / 1048576.0:F1} MB";

    protected void OnFileSelected(InputFileChangeEventArgs e) => ImportFile = e.File;
    protected void ClearImportFile() => ImportFile = null;

    protected async Task ConfirmImport()
    {
        if (ImportFile is null) return;

        await using var stream = ImportFile.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024);
        await TransactionService.ImportCsvAsync(stream);
        ImportFile = null;

        await RefreshTotalsAsync();
        await ResetAndLoadFirstPageAsync();
    }

    protected DateTime NewDate { get; set; } = DateTime.Today;
    protected string NewDescription { get; set; } = string.Empty;
    protected string NewSubDescription { get; set; } = string.Empty;
    protected string NewType { get; set; } = "Debit";
    protected decimal NewAmount { get; set; }
    protected decimal NewBalance { get; set; }

    protected async Task SaveTransaction()
    {
        await TransactionService.AddAsync(new Transaction
        {
            Date = NewDate,
            Description = NewDescription,
            SubDescription = NewSubDescription,
            Type = NewType,
            Amount = NewAmount,
            Balance = NewBalance,
        });

        await RefreshTotalsAsync();
        await ResetAndLoadFirstPageAsync();
    }

    protected async Task OnSearchInput(ChangeEventArgs e)
    {
        SearchQuery = e.Value?.ToString() ?? string.Empty;
        await ResetAndLoadFirstPageAsync();
    }

    protected async Task LoadMoreTransactions()
    {
        if (IsLoadMoreLoading || !HasMoreTransactions)
            return;

        IsLoadMoreLoading = true;
        try
        {
            var next = await TransactionService.GetPageAsync(
                skip: Transactions.Count,
                take: LazyLoadBatchSize,
                searchQuery: LastAppliedSearch);

            Transactions.AddRange(next);
        }
        finally
        {
            IsLoadMoreLoading = false;
        }
    }

    private async Task ResetAndLoadFirstPageAsync()
    {
        IsTableLoading = true;
        try
        {
            LastAppliedSearch = SearchQuery.Trim();
            TotalCount = await TransactionService.GetCountAsync(LastAppliedSearch);

            Transactions = await TransactionService.GetPageAsync(
                skip: 0,
                take: LazyLoadBatchSize,
                searchQuery: LastAppliedSearch);
        }
        finally
        {
            IsTableLoading = false;
        }
    }

    private async Task RefreshTotalsAsync()
    {
        var totals = await TransactionService.GetTotalsAsync();
        TotalSpending = totals.TotalSpending;
        TotalIncome = totals.TotalIncome;
    }
}
