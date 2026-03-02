namespace SmartFinances.Web.Services.Imports;

public sealed class ImportBatchListItem
{
    public int Id { get; init; }
    public string FileName { get; init; } = string.Empty;
    public DateTime StartedAtUtc { get; init; }
    public int TotalRows { get; init; }
    public int DuplicateRows { get; init; }
    public int InsertedRows { get; init; }
    public SmartFinances.Web.Models.Imports.ImportBatchStatus Status { get; init; }
}
