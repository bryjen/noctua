namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidOptions
{
    public const string SectionName = "Plaid";

    public string ClientId { get; set; } = string.Empty;
    public string Secret { get; set; } = string.Empty;
    public string Environment { get; set; } = "sandbox";
    public string? Webhook { get; set; }
    public string ClientName { get; set; } = "SmartFinances Debug";
    public string[] CountryCodes { get; set; } = ["US", "CA"];
    public string Language { get; set; } = "en";
}
