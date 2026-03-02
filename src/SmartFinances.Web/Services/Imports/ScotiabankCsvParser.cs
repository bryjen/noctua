using System.Globalization;

namespace SmartFinances.Web.Services.Imports;

public sealed class ScotiabankCsvParser : ITransactionCsvParser
{
    public string Provider => "scotiabank";

    public bool CanParse(string? providerHint, string fileName)
    {
        if (!string.IsNullOrWhiteSpace(providerHint) &&
            providerHint.Contains("scotia", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return fileName.Contains("scotia", StringComparison.OrdinalIgnoreCase)
               || fileName.Contains("bank", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase);
    }

    public bool TryParse(string line, out ParsedTransactionRow row, out string error)
    {
        row = null!;
        error = string.Empty;

        var cols = ParseCsvLine(line);
        if (cols.Length < 7)
        {
            error = "Expected at least 7 columns.";
            return false;
        }

        if (!DateTime.TryParse(cols[1], CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            error = "Invalid date.";
            return false;
        }

        if (!decimal.TryParse(cols[5], NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.InvariantCulture,
                out var amount))
        {
            error = "Invalid amount.";
            return false;
        }

        if (!decimal.TryParse(cols[6], NumberStyles.Number | NumberStyles.AllowCurrencySymbol, CultureInfo.InvariantCulture,
                out var balance))
        {
            error = "Invalid balance.";
            return false;
        }

        var type = NormalizeType(cols[4]);

        row = new ParsedTransactionRow
        {
            Date = date,
            Description = cols[2].Trim(),
            SubDescription = cols[3].Trim(),
            Type = type,
            Amount = amount,
            Balance = balance,
            RawDate = cols[1],
            RawDescription = cols[2],
            RawSubDescription = cols[3],
            RawType = cols[4],
            RawAmount = cols[5],
            RawBalance = cols[6],
        };

        return true;
    }

    private static string NormalizeType(string raw)
    {
        var normalized = raw.Trim();

        if (normalized.Equals("debit", StringComparison.OrdinalIgnoreCase))
            return "Debit";

        if (normalized.Equals("credit", StringComparison.OrdinalIgnoreCase))
            return "Credit";

        return normalized;
    }

    private static string[] ParseCsvLine(string line)
    {
        var fields = new List<string>();
        var i = 0;

        while (i < line.Length)
        {
            if (line[i] == '"')
            {
                i++;
                var sb = new System.Text.StringBuilder();
                while (i < line.Length)
                {
                    if (line[i] == '"' && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i += 2;
                    }
                    else if (line[i] == '"')
                    {
                        i++;
                        break;
                    }
                    else
                    {
                        sb.Append(line[i++]);
                    }
                }

                fields.Add(sb.ToString());
                if (i < line.Length && line[i] == ',') i++;
            }
            else
            {
                var end = line.IndexOf(',', i);
                if (end == -1) end = line.Length;
                fields.Add(line[i..end]);
                i = end + 1;
            }
        }

        return [.. fields];
    }
}
