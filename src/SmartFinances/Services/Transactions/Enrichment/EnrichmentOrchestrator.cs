using SmartFinances.Models.Transactions;

namespace SmartFinances.Services.Transactions.Enrichment;

public record EnrichmentFilterResult(
    List<Transaction> UnEnrichable,
    List<Transaction> Enrichable);

/// <summary>
/// Defines a transaction enrichment strategy. Implementations enrich transactions via external APIs or local caches,
/// with sequential chaining support for multi-step enrichment pipelines (e.g., Plaid → Custom fallback).
/// </summary>
public interface IEnrichmentStage
{
    /// <summary>
    /// Filters transactions into enrichable and unenrichable groups based on enricher requirements.
    /// Enrichable transactions meet minimum criteria (e.g., non-empty description for Plaid).
    /// Unenrichable transactions are passed downstream in the enrichment pipeline.
    /// </summary>
    /// <param name="transactions">Input transaction batch to classify</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Partitioned transactions: unenrichable (for pipeline passthrough), enrichable (for this enricher)</returns>
    public Task<EnrichmentFilterResult> FilterEnrichable(IReadOnlyList<Transaction> transactions, CancellationToken ct = default);

    /// <summary>
    /// Enriches transactions and caches results for reuse. Called only on FilterEnrichable-approved transactions.
    /// Applies cached enrichments where available, calls external API for cache misses, and updates persistent cache.
    /// </summary>
    /// <param name="transactions">Pre-filtered enrichable transactions (must pass FilterEnrichable first)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Enriched transactions with merchant/category data populated; unenriched transactions returned as-is for pipeline chaining</returns>
    public Task<IReadOnlyList<Transaction>> EnrichAndCacheAsync(IReadOnlyList<Transaction> transactions, CancellationToken ct = default);
}

public sealed class EnrichmentOrchestrator(IReadOnlyList<IEnrichmentStage> enrichers)
{
    public async Task<IReadOnlyList<Transaction>> EnrichAsync(
        IReadOnlyList<Transaction> transactions,
        CancellationToken ct = default)
    {
        var current = new List<Transaction>(transactions);

        foreach (var enricher in enrichers)
        {
            var filterResults = await enricher.FilterEnrichable(current, ct);
            await enricher.EnrichAndCacheAsync(filterResults.Enrichable, ct);
            current = filterResults.UnEnrichable;
        }

        // returns all transactions (enriched + whatever couldn't be enriched)
        var enriched = transactions.Where(t => !current.Contains(t)).ToList();
        enriched.AddRange(current);

        return enriched.AsReadOnly();
    }
}