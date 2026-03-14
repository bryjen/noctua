using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Going.Plaid;

namespace SmartFinances.Web.Configuration.Options;

public sealed class FullPlaidOptions
{
    public const string SectionName = "Plaid";
    public const string PlaidOptionsCoreSectionName = "Core";
    
    [JsonPropertyName(PlaidOptionsCoreSectionName)]
    [ConfigurationKeyName(PlaidOptionsCoreSectionName)]
    public PlaidOptions PlaidOptions { get; set; } = new();
    
    [JsonPropertyName(PlaidSecrets.SectionName)]
    [ConfigurationKeyName(PlaidSecrets.SectionName)]
    public PlaidSecrets Secrets { get; set; } = new();
    
    [JsonPropertyName(PlaidSyncOptions.SectionName)]
    [ConfigurationKeyName(PlaidSyncOptions.SectionName)]
    public PlaidSyncOptions SyncOptions  { get; set; } = new();
}

public sealed class PlaidSecrets
{
    public const string SectionName = "Secrets";
    
    public string Sandbox { get; set; } = string.Empty;
    public string Production { get; set; } = string.Empty;
}

public sealed class PlaidSyncOptions
{
    public const string SectionName = "Sync";
    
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
