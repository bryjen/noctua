namespace SmartFinances.Web.Configuration.Options;

public sealed class PlaidSyncOptions
{
    public const string SectionName = "PlaidSync";

    /// <summary>
    /// Public webhook URL Plaid should call for SYNC_UPDATES_AVAILABLE events.
    /// Example: https://app.example.com/api/plaid/webhook
    /// </summary>
    public string? WebhookUrl { get; set; }

    /// <summary>
    /// Number of historical days requested during Link token creation.
    /// Plaid supports 1..730; default is 90.
    /// </summary>
    public int TransactionsDaysRequested { get; set; } = 90;

    /// <summary>
    /// Maximum retries for TRANSACTIONS_SYNC_MUTATION_DURING_PAGINATION.
    /// </summary>
    public int MutationRetryLimit { get; set; } = 3;
}
