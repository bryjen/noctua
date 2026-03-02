using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;

namespace SmartFinances.Web.Services;

public class TransactionService(AppDbContext db)
{
    /// <summary>
    /// Returns a page of transactions ordered from most recent to oldest.
    /// </summary>
    public Task<List<Transaction>> GetPageAsync(int skip, int take, string? searchQuery = null)
    {
        var query = BuildQuery(searchQuery);

        return query
            .OrderByDescending(t => t.Date)
            .Skip(skip)
            .Take(take)
            .ToListAsync();
    }

    /// <summary>
    /// Returns the total transaction count for the current search filter.
    /// </summary>
    public Task<int> GetCountAsync(string? searchQuery = null)
    {
        return BuildQuery(searchQuery).CountAsync();
    }

    /// <summary>
    /// Returns total spending and income across all transactions.
    /// </summary>
    public async Task<(decimal TotalSpending, decimal TotalIncome)> GetTotalsAsync()
    {
        var spending = await db.Transactions
            .Where(t => t.Type == "Debit" || t.Type == "debit")
            .SumAsync(t => (decimal?)(t.Amount < 0 ? -t.Amount : t.Amount)) ?? 0m;

        var income = await db.Transactions
            .Where(t => t.Type == "Credit" || t.Type == "credit")
            .SumAsync(t => (decimal?)t.Amount) ?? 0m;

        return (spending, income);
    }

    /// <summary>
    /// Adds one transaction and persists it immediately.
    /// </summary>
    public async Task AddAsync(Transaction transaction)
    {
        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Imports transactions from CSV data and returns the number of rows imported.
    /// </summary>
    public async Task<int> ImportCsvAsync(Stream csvStream)
    {
        using var reader = new StreamReader(csvStream);
        var imported = 0;

        while (!reader.EndOfStream)
        {
            var line = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(line)) continue;

            var cols = ParseCsvLine(line);
            if (cols.Length < 7) continue;

            if (!DateTime.TryParse(cols[1], out var date)) continue;
            if (!decimal.TryParse(cols[5], out var amount)) continue;
            if (!decimal.TryParse(cols[6], out var balance)) continue;

            db.Transactions.Add(new Transaction
            {
                Filter = cols[0],
                Date = date,
                Description = cols[2].Trim(),
                SubDescription = cols[3].Trim(),
                Type = cols[4].Trim(),
                Amount = amount,
                Balance = balance,
            });
            imported++;
        }

        await db.SaveChangesAsync();
        return imported;
    }

    /// <summary>
    /// Splits a CSV line while honoring quoted fields and escaped quotes.
    /// </summary>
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

    private IQueryable<Transaction> BuildQuery(string? searchQuery)
    {
        var query = db.Transactions.AsNoTracking();

        if (string.IsNullOrWhiteSpace(searchQuery))
            return query;

        var term = searchQuery.Trim();
        var pattern = $"%{term}%";

        return query.Where(t =>
            EF.Functions.Like(t.Description, pattern) ||
            EF.Functions.Like(t.SubDescription, pattern));
    }
}
