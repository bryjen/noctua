using SmartFinances.Web.Models.Imports;

namespace SmartFinances.Web.Services.Imports;

public sealed class ImportExecutionResult
{
    public int BatchId { get; init; }
    public ImportBatchStatus Status { get; init; }
    public int TotalRows { get; init; }
    public int InsertedRows { get; init; }
    public int DuplicateRows { get; init; }
    public int FailedRows { get; init; }
    public int WarningRows { get; init; }
    public string? ErrorMessage { get; init; }
}
