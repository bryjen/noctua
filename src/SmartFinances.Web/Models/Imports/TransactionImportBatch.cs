namespace SmartFinances.Web.Models.Imports;

public class TransactionImportBatch
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public ImportBatchStatus Status { get; set; }
    public int TotalRows { get; set; }
    public int ParsedRows { get; set; }
    public int InsertedRows { get; set; }
    public int DuplicateRows { get; set; }
    public int FailedRows { get; set; }
    public int WarningRows { get; set; }
    public string? ErrorMessage { get; set; }
    public List<TransactionImportRow> Rows { get; set; } = [];
}
