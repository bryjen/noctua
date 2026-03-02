using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using SmartFinances.Web.Models.Imports;
using SmartFinances.Web.Services;
using SmartFinances.Web.Services.Imports;

namespace SmartFinances.Web.Pages.Core.Transactions;

public partial class Import : ComponentBase
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024;
    private const int HistoryPageSize = 5;

    [Inject]
    private TransactionImportService ImportService { get; set; } = null!;

    [Inject]
    private NavigationManager NavigationManager { get; set; } = null!;

    protected IBrowserFile? SelectedFile { get; set; }
    protected bool IsDragOver { get; set; }
    protected bool IsImporting { get; set; }
    protected bool IsHistoryLoading { get; set; }
    protected bool IsLoadingPrevious { get; set; }
    protected bool IsLoadingAll { get; set; }
    protected List<ImportBatchListItem> History { get; set; } = [];
    protected int TotalHistoryCount { get; set; }
    protected string? LastImportSummary { get; set; }

    protected string SelectedFileSize => SelectedFile is null
        ? string.Empty
        : FormatBytes(SelectedFile.Size);

    protected bool CanImport => SelectedFile is not null && !IsImporting;
    protected bool HasMoreHistory => History.Count < TotalHistoryCount;

    protected override async Task OnInitializedAsync()
    {
        await RefreshHistoryAsync();
    }

    protected void OnFileSelected(InputFileChangeEventArgs e)
    {
        SelectedFile = e.File;
        LastImportSummary = null;
    }

    protected void ClearSelectedFile()
    {
        SelectedFile = null;
    }

    protected async Task ImportCsvAsync()
    {
        if (SelectedFile is null || IsImporting)
            return;

        IsImporting = true;

        try
        {
            await using var stream = SelectedFile.OpenReadStream(MaxFileSizeBytes);
            var result = await ImportService.ImportAsync(stream, SelectedFile.Name, providerHint: "scotiabank");

            LastImportSummary = BuildSummary(result);
            SelectedFile = null;
            await RefreshHistoryAsync();
        }
        catch (Exception ex)
        {
            LastImportSummary = $"Import failed: {ex.Message}";
        }
        finally
        {
            IsImporting = false;
        }
    }

    protected async Task LoadPreviousImportsAsync()
    {
        if (!HasMoreHistory || IsLoadingPrevious)
            return;

        IsLoadingPrevious = true;
        try
        {
            var next = await ImportService.GetHistoryPageAsync(History.Count, HistoryPageSize);
            History.AddRange(next);
        }
        finally
        {
            IsLoadingPrevious = false;
        }
    }

    protected async Task ViewAllAsync()
    {
        if (IsLoadingAll || !HasMoreHistory)
            return;

        IsLoadingAll = true;
        try
        {
            while (HasMoreHistory)
            {
                var next = await ImportService.GetHistoryPageAsync(History.Count, HistoryPageSize);
                if (next.Count == 0)
                    break;

                History.AddRange(next);
            }
        }
        finally
        {
            IsLoadingAll = false;
        }
    }

    protected void ExportLogs()
    {
        if (History.Count == 0)
            return;

        var sb = new StringBuilder();
        sb.AppendLine("Filename,DateTimeUtc,TotalRows,Duplicates,Inserted,Status");

        foreach (var item in History)
        {
            sb.AppendLine(string.Join(',',
                EscapeCsv(item.FileName),
                EscapeCsv(item.StartedAtUtc.ToString("O")),
                item.TotalRows,
                item.DuplicateRows,
                item.InsertedRows,
                EscapeCsv(item.Status.ToString().ToUpperInvariant())));
        }

        var csvUri = $"data:text/csv;charset=utf-8,{Uri.EscapeDataString(sb.ToString())}";
        NavigationManager.NavigateTo(csvUri, forceLoad: true);
    }

    protected string StatusClass(ImportBatchStatus status) => status switch
    {
        ImportBatchStatus.Success => "bg-emerald-500/10 text-emerald-400",
        ImportBatchStatus.Partial => "bg-amber-500/10 text-amber-400",
        ImportBatchStatus.Failed => "bg-red-500/10 text-red-400",
        ImportBatchStatus.Processing => "bg-blue-500/10 text-blue-400",
        _ => "bg-zinc-500/10 text-zinc-300",
    };

    protected string StatusLabel(ImportBatchStatus status) => status.ToString().ToUpperInvariant();

    private async Task RefreshHistoryAsync()
    {
        IsHistoryLoading = true;

        try
        {
            TotalHistoryCount = await ImportService.GetHistoryCountAsync();
            History = await ImportService.GetHistoryPageAsync(0, HistoryPageSize);
        }
        finally
        {
            IsHistoryLoading = false;
        }
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1048576) return $"{bytes / 1024d:F1} KB";
        return $"{bytes / 1048576d:F1} MB";
    }

    private static string BuildSummary(ImportExecutionResult result)
    {
        return $"{result.Status}: inserted {result.InsertedRows}, duplicates {result.DuplicateRows}, warnings {result.WarningRows}, failed {result.FailedRows}.";
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";

        return value;
    }
}
