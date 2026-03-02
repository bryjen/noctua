namespace SmartFinances.Web.Models.Imports;

public class TransactionImportRow
{
    public int Id { get; set; }
    public int BatchId { get; set; }
    public int RowNumber { get; set; }
    public ImportRowOutcome Outcome { get; set; }
    public string? Message { get; set; }
    public string? RawDate { get; set; }
    public string? RawDescription { get; set; }
    public string? RawSubDescription { get; set; }
    public string? RawType { get; set; }
    public string? RawAmount { get; set; }
    public string? RawBalance { get; set; }
    public int? InsertedTransactionId { get; set; }

    public TransactionImportBatch Batch { get; set; } = null!;
    public Transaction? InsertedTransaction { get; set; }
}
