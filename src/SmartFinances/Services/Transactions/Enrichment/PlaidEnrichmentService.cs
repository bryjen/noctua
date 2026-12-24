using Going.Plaid;
using Going.Plaid.Entity;
using Going.Plaid.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SmartFinances.Data;
using SmartFinances.Models;
using SmartFinances.Models.Transactions;
using SmartFinances.Services.Correlation;
using SmartFinances.Services.Plaid.Infrastructure;
using SmartFinances.Services.Transactions.Enrichment;
using AppTransaction = SmartFinances.Models.Transactions.Transaction;

namespace SmartFinances.Services.Transactions.Enrichment;

// notes:
// - descriptions cannot be empty/null: `Plaid /transactions/enrich failed [INVALID_FIELD]: description must be non-empty`

public sealed class PlaidEnrichmentService(
    IDbContextFactory<AppDbContext> dbFactory,
    PlaidClientFactory plaidClientFactory, 
    IOperationContext operationContext, 
    ILogger<PlaidEnrichmentService> logger)
{
    public async Task<(IReadOnlyList<AppTransaction> UnEnrichableTransactions, IReadOnlyList<AppTransaction> EnrichableTransactions)>
        FilterEnrichable(IReadOnlyList<AppTransaction> transactions)
    {
        var enrichable = new List<AppTransaction>();
        var unEnrichable = new List<AppTransaction>();

        foreach (var tx in transactions)
        {
            if (string.IsNullOrWhiteSpace(tx.Description))
            {
                unEnrichable.Add(tx);
            }
            else
            {
                enrichable.Add(tx);
            }
        }

        logger.LogInformation("Filtered enrichable transactions. total={Total} enrichable={Enrichable} unenrichable={UnEnrichable}", 
            transactions.Count, enrichable.Count, unEnrichable.Count);

        return (unEnrichable, enrichable);
    }

    internal async Task EnrichInternalAsync(
        IReadOnlyList<AppTransaction> transactions,
        List<string> keys,
        CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);

        // todo
        /*
        var cached = await db.EnrichmentCache
            .Where(e => keys.Contains(e.Description))
            .ToDictionaryAsync(e => e.Description, e => e.MerchantId, ct);
         */
        var cached = new Dictionary<string, Guid>();

        foreach (var tx in transactions)
        {
            var key = tx.Description.Trim().ToUpperInvariant();
            if (cached.TryGetValue(key, out var merchantId))
            {
                tx.MerchantId = merchantId;
            }
        }

        var misses = transactions
            .Where(t => !cached.ContainsKey(t.Description.Trim().ToUpperInvariant()))
            .ToList();

        if (misses.Count == 0) return;

        var enrichInput = misses
            .Select(t => new ClientProvidedTransaction
            {
                Id = t.Id.ToString(),
                Description = t.Description,
                Amount = Math.Abs(t.Amount),
                IsoCurrencyCode = t.Currency ?? "USD",
                Direction = t.Amount > 0
                    ? EnrichTransactionDirection.Outflow
                    : EnrichTransactionDirection.Inflow,
                DatePosted = DateOnly.FromDateTime(t.Date)
            })
            .DistinctBy(x => x.Description.Trim().ToUpperInvariant())
            .ToList();

        TransactionsEnrichResponse response;
        try
        {
            response = await CallPlaidEnrichAsync(enrichInput, ct);
        }
        catch
        {
            return;
        }

        foreach (var enriched in response.EnrichedTransactions)
        {
            var e = enriched.Enrichments;
            var entityId = e?.MerchantName ?? enriched.Description ?? string.Empty;
            if (string.IsNullOrWhiteSpace(entityId)) continue;

            var existing = await db.Merchants.FirstOrDefaultAsync(m => m.PlaidEntityId == entityId, ct);
            if (existing is null)
            {
                existing = new Merchant
                {
                    PlaidEntityId = entityId,
                    Name = e?.MerchantName ?? enriched.Description ?? string.Empty,
                    LogoUrl = e?.LogoUrl,
                    Website = e?.Website,
                    PfcPrimary = e?.PersonalFinanceCategory?.Primary?.ToString(),
                    PfcDetailed = e?.PersonalFinanceCategory?.Detailed?.ToString()
                };
                db.Merchants.Add(existing);
                await db.SaveChangesAsync(ct);
            }

            var cacheKey = (enriched.Description ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(cacheKey) && !cached.ContainsKey(cacheKey))
            {
                db.EnrichmentCache.Add(new EnrichmentCache
                {
                    // todo
                    // Description = cacheKey,
                    MerchantId = existing.Id
                });
                cached[cacheKey] = existing.Id;
            }
        }

        await db.SaveChangesAsync(ct);

        foreach (var tx in misses)
        {
            var key = tx.Description.Trim().ToUpperInvariant();
            if (cached.TryGetValue(key, out var merchantId))
            {
                tx.MerchantId = merchantId;
            }
        }
    }

    private async Task<TransactionsEnrichResponse> CallPlaidEnrichAsync(
        IReadOnlyList<ClientProvidedTransaction> transactions,
        CancellationToken ct,
        PlaidEnvironment environment = PlaidEnvironment.Production,
        string accountType = "depository")
    {
        var client = plaidClientFactory.GetClient(environment);

        var request = new TransactionsEnrichRequest
        {
            AccountType = accountType,
            Transactions = [..transactions],
            Options = new TransactionsEnrichRequestOptions
            {
                PersonalFinanceCategoryVersion = PersonalFinanceCategoryVersion.V2
            }
        };

        var response = await client.TransactionsEnrichAsync(request);

        if (!response.IsSuccessStatusCode || response.Error is not null)
        {
            var code = response.Error?.ErrorCode ?? "unknown_error";
            var msg = response.Error?.ErrorMessage ?? "Unknown Plaid enrich error.";
            throw new InvalidOperationException($"Plaid /transactions/enrich failed [{code}]: {msg}");
        }

        return response;
    }
}

/// Adapter over <see cref="PlaidEnrichmentService"/>, to be fit into <see cref="EnrichmentOrchestrator"/>.
public class PlaidEnrichmentStage(PlaidEnrichmentService plaidEnrichmentService) : IEnrichmentStage
{
    /// <inheritdoc/>
    public async Task<EnrichmentFilterResult> FilterEnrichable(
        IReadOnlyList<AppTransaction> transactions, 
        CancellationToken ct = default)
    {
        var (unenrichable, enrichable) = await plaidEnrichmentService.FilterEnrichable(transactions);
        return new EnrichmentFilterResult(unenrichable.ToList(), enrichable.ToList());
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<AppTransaction>> EnrichAndCacheAsync(
        IReadOnlyList<AppTransaction> transactions, 
        CancellationToken ct = default)
    {
        if (transactions.Count == 0) 
            return transactions;

        var keys = transactions
            .Select(t => t.Description.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        await plaidEnrichmentService.EnrichInternalAsync(transactions, keys, ct);

        return transactions;
    }
}
