using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Going.Plaid;

namespace SmartFinances.Web.Configuration.Options;

public sealed class FullPlaidOptions
{
    public const string SectionName = "Plaid";
    
    public string ClientId { get; set; } = string.Empty;
    public string ClientName { get; set; } = "SmartFinances";
    public string Language { get; set; } = "en";
    public string[] CountryCodes { get; set; } = ["US"];
    public ApiVersion ApiVersion { get; set; } = ApiVersion.v20200914;

    public PlaidEnvOptions Sandbox { get; set; } = new();
    public PlaidEnvOptions Production { get; set; } = new();
    public PlaidWebhookOptions Webhook { get; set; } = new();
}

public sealed class PlaidEnvOptions
{
    public string Secret { get; set; } = string.Empty;
    public string? WebhookUrl { get; set; }
}

public sealed class PlaidWebhookOptions
{
    public int TransactionsDaysRequested { get; set; } = 90;
    public int MutationRetryLimit { get; set; } = 3;
}
