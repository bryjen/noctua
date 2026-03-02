using Microsoft.EntityFrameworkCore;
using SmartFinances.Web.Data;
using SmartFinances.Web.Models;
using SmartFinances.Web.Models.Imports;
using SmartFinances.Web.Services.Imports;

namespace SmartFinances.Web.Services;

public class TransactionImportService(
    AppDbContext db,
    IEnumerable<ITransactionCsvParser> parsers)
{
    /// <summary>
    /// Imports a CSV stream into transactions and records batch/row outcomes.
    /// </summary>
    public async Task<ImportExecutionResult> ImportAsync(
        Stream csvStream,
        string fileName,
        string? providerHint = null,
        CancellationToken cancellationToken = default)
    {
        var parser = ResolveParser(providerHint, fileName);
        var batch = new TransactionImportBatch
        {
            FileName = Truncate(fileName, 255),
            Provider = parser.Provider,
            StartedAtUtc = DateTime.UtcNow,
            Status = ImportBatchStatus.Queued,
        };

        db.TransactionImportBatches.Add(batch);

        try
        {
            batch.Status = ImportBatchStatus.Processing;

            using var reader = new StreamReader(csvStream);
            string? line;
            var rowNumber = 0;

            while ((line = await reader.ReadLineAsync(cancellationToken)) is not null)
            {
                rowNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                batch.TotalRows++;

                if (!parser.TryParse(line, out var parsed, out var error))
                {
                    batch.FailedRows++;
                    batch.Rows.Add(new TransactionImportRow
                    {
                        RowNumber = rowNumber,
                        Outcome = ImportRowOutcome.Failed,
                        Message = Truncate(error, 512),
                    });
                    continue;
                }

                batch.ParsedRows++;

                if (await IsExactDuplicateAsync(parsed, cancellationToken))
                {
                    batch.DuplicateRows++;
                    batch.Rows.Add(new TransactionImportRow
                    {
                        RowNumber = rowNumber,
                        Outcome = ImportRowOutcome.Duplicate,
                        Message = "Exact duplicate found.",
                        RawDate = parsed.RawDate,
                        RawDescription = parsed.RawDescription,
                        RawSubDescription = parsed.RawSubDescription,
                        RawType = parsed.RawType,
                        RawAmount = parsed.RawAmount,
                        RawBalance = parsed.RawBalance,
                    });
                    continue;
                }

                var hasNearMatch = await HasNearMatchWarningAsync(parsed, cancellationToken);
                var transaction = new Transaction
                {
                    Date = parsed.Date,
                    Description = parsed.Description,
                    SubDescription = parsed.SubDescription,
                    Type = parsed.Type,
                    Amount = parsed.Amount,
                    Balance = parsed.Balance,
                };

                db.Transactions.Add(transaction);
                batch.InsertedRows++;

                if (hasNearMatch)
                {
                    batch.WarningRows++;
                }

                batch.Rows.Add(new TransactionImportRow
                {
                    RowNumber = rowNumber,
                    Outcome = hasNearMatch ? ImportRowOutcome.Warning : ImportRowOutcome.Inserted,
                    Message = hasNearMatch
                        ? "Potential near-duplicate (same amount, type, similar description within ±1 day)."
                        : null,
                    RawDate = parsed.RawDate,
                    RawDescription = parsed.RawDescription,
                    RawSubDescription = parsed.RawSubDescription,
                    RawType = parsed.RawType,
                    RawAmount = parsed.RawAmount,
                    RawBalance = parsed.RawBalance,
                    InsertedTransaction = transaction,
                });
            }

            batch.CompletedAtUtc = DateTime.UtcNow;
            batch.Status = ResolveBatchStatus(batch);

            await db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            batch.CompletedAtUtc = DateTime.UtcNow;
            batch.Status = ImportBatchStatus.Failed;
            batch.ErrorMessage = Truncate(ex.Message, 1024);
            await db.SaveChangesAsync(cancellationToken);
        }

        return new ImportExecutionResult
        {
            BatchId = batch.Id,
            Status = batch.Status,
            TotalRows = batch.TotalRows,
            InsertedRows = batch.InsertedRows,
            DuplicateRows = batch.DuplicateRows,
            FailedRows = batch.FailedRows,
            WarningRows = batch.WarningRows,
            ErrorMessage = batch.ErrorMessage,
        };
    }

    /// <summary>
    /// Returns paged import history ordered by most recent first.
    /// </summary>
    public async Task<List<ImportBatchListItem>> GetHistoryPageAsync(int skip, int take, CancellationToken cancellationToken = default)
    {
        return await db.TransactionImportBatches
            .AsNoTracking()
            .OrderByDescending(b => b.StartedAtUtc)
            .Skip(skip)
            .Take(take)
            .Select(b => new ImportBatchListItem
            {
                Id = b.Id,
                FileName = b.FileName,
                StartedAtUtc = b.StartedAtUtc,
                TotalRows = b.TotalRows,
                DuplicateRows = b.DuplicateRows,
                InsertedRows = b.InsertedRows,
                Status = b.Status,
            })
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Returns the total number of import batches.
    /// </summary>
    public Task<int> GetHistoryCountAsync(CancellationToken cancellationToken = default)
    {
        return db.TransactionImportBatches.CountAsync(cancellationToken);
    }

    private ITransactionCsvParser ResolveParser(string? providerHint, string fileName)
    {
        var parser = parsers.FirstOrDefault(p => p.CanParse(providerHint, fileName));
        if (parser is null)
            throw new InvalidOperationException("No CSV parser is registered for this file/provider.");

        return parser;
    }

    private async Task<bool> IsExactDuplicateAsync(ParsedTransactionRow row, CancellationToken cancellationToken)
    {
        var typeLower = row.Type.ToLowerInvariant();

        return await db.Transactions
            .AsNoTracking()
            .AnyAsync(t =>
                t.Date == row.Date &&
                t.Description == row.Description &&
                t.SubDescription == row.SubDescription &&
                t.Type.ToLower() == typeLower &&
                t.Amount == row.Amount &&
                t.Balance == row.Balance,
                cancellationToken);
    }

    private async Task<bool> HasNearMatchWarningAsync(ParsedTransactionRow row, CancellationToken cancellationToken)
    {
        var minDate = row.Date.Date.AddDays(-1);
        var maxDateExclusive = row.Date.Date.AddDays(2);
        var typeLower = row.Type.ToLowerInvariant();

        var candidates = await db.Transactions
            .AsNoTracking()
            .Where(t =>
                t.Type.ToLower() == typeLower &&
                t.Amount == row.Amount &&
                t.Date >= minDate &&
                t.Date < maxDateExclusive)
            .Select(t => new { t.Date, t.Description, t.SubDescription })
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
            return false;

        var description = NormalizeText(row.Description);
        var subDescription = NormalizeText(row.SubDescription);

        return candidates.Any(c =>
            NormalizeText(c.Description) == description &&
            NormalizeText(c.SubDescription) == subDescription);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return string.Join(' ', value
            .Trim()
            .ToLowerInvariant()
            .Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static ImportBatchStatus ResolveBatchStatus(TransactionImportBatch batch)
    {
        if (batch.InsertedRows == 0 && batch.FailedRows > 0)
            return ImportBatchStatus.Failed;

        if (batch.FailedRows > 0 || batch.WarningRows > 0 || batch.DuplicateRows > 0)
            return ImportBatchStatus.Partial;

        if (batch.InsertedRows > 0)
            return ImportBatchStatus.Success;

        return ImportBatchStatus.Failed;
    }

    private static string Truncate(string value, int maxLength)
    {
        return value.Length <= maxLength ? value : value[..maxLength];
    }
}

