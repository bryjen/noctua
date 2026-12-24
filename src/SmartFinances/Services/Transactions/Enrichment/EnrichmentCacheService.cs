using Microsoft.EntityFrameworkCore;
using SmartFinances.Data;
using SmartFinances.Models.Transactions;

namespace SmartFinances.Services.Transactions.Enrichment;

public class EnrichmentCacheService(IDbContextFactory<AppDbContext> dbFactory)
{
    public async Task AddEnrichmentCache(
        EnrichmentCache enrichmentCache,
        CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        db.EnrichmentCache.Add(enrichmentCache);
        await db.SaveChangesAsync(ct);
    }
    
}

public static class EnrichmentCacheHelpers
{
}

/// Adapter over <see cref="PlaidEnrichmentService"/>, to be fit into <see cref="EnrichmentOrchestrator"/>.
public class EnrichmentCacheStage() : IEnrichmentStage
{
    /// <inheritdoc/>
    public Task<EnrichmentFilterResult> FilterEnrichable(IReadOnlyList<Transaction> transactions, CancellationToken ct = default)
    {
        // Cache lookup isn't written yet: pass everything on to the next stage.
        return Task.FromResult(new EnrichmentFilterResult(UnEnrichable: transactions.ToList(), Enrichable: []));
    }

    /// <inheritdoc/>
    public Task<IReadOnlyList<Transaction>> EnrichAndCacheAsync(IReadOnlyList<Transaction> transactions, CancellationToken ct = default)
    {
        return Task.FromResult(transactions);
    }
}
