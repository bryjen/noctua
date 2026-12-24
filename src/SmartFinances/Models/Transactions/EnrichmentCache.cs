using SmartFinances.Models.Enums.Shared;
using SmartFinances.Services.Plaid.Infrastructure;

namespace SmartFinances.Models.Transactions;

/// Memory entry of an attempted enrichment.
/// <br/>
/// <br/>
/// Think of the total enrichment cache as a list of these values. A <b>positive</b> cache
/// is a successful enrichment, which can then be reused instead of calling the enrichment
/// API (saves credits).
/// A <b>negative</b> cache is a key that couldn't be enriched through the API, saved so
/// that we know not to bother resending matching transactions to the API. Represented by
/// <see cref="EnrichmentStatus"/> value of <c>Unresolved</c>>.
public class EnrichmentCache
{
    // composite key: (DescriptorKey, Vendor, Environment)
    // see appdbcontext configuration
    public string DescriptorKey { get; set; } = string.Empty;
    public string Vendor { get; set; } = string.Empty;
    public PlaidEnvironment Environment { get; set; }

    public EnrichmentStatus Status { get; set; }
    public Guid? MerchantId { get; set; }
    public Merchant? Merchant { get; set; }

    public ConfidenceLevel? Confidence { get; set; }
    public int NormalizerVersion { get; set; }
    public DateTime ResolvedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    /// Debugging only.
    /// Allows us to see what a key represents & spots collisions
    public string? SampleDescription { get; set; }
}

public enum EnrichmentStatus { Resolved, Unresolved }