namespace SmartFinances.Web.Services.Imports;

public sealed class ParsedTransactionRow
{
    public required DateTime Date { get; init; }
    public required string Description { get; init; }
    public string SubDescription { get; init; } = string.Empty;
    public required string Type { get; init; }
    public required decimal Amount { get; init; }
    public required decimal Balance { get; init; }

    public string? RawDate { get; init; }
    public string? RawDescription { get; init; }
    public string? RawSubDescription { get; init; }
    public string? RawType { get; init; }
    public string? RawAmount { get; init; }
    public string? RawBalance { get; init; }
}
