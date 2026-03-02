namespace SmartFinances.Web.Services.Imports;

public interface ITransactionCsvParser
{
    string Provider { get; }
    bool CanParse(string? providerHint, string fileName);
    bool TryParse(string line, out ParsedTransactionRow row, out string error);
}
