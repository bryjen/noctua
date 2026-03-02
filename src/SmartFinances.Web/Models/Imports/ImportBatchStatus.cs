namespace SmartFinances.Web.Models.Imports;

public enum ImportBatchStatus
{
    Queued = 0,
    Processing = 1,
    Success = 2,
    Partial = 3,
    Failed = 4,
}
