using SmartFinances.Services.Plaid.Infrastructure;

namespace SmartFinances.Models.Plaid;

public sealed class PlaidItem
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public required string PlaidItemId { get; set; }
    public required string AccessToken { get; set; }
    public string? Cursor { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? InstitutionName { get; set; }
    public bool InitialUpdateComplete { get; set; }
    public bool HistoricalUpdateComplete { get; set; }
    public DateTimeOffset? LastWebhookReceivedAt { get; set; }
    public PlaidEnvironment Environment { get; set; } = PlaidEnvironment.Production;
}
