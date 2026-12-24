using SmartFinances.Services.Plaid.Infrastructure;

namespace SmartFinances.Models.Plaid;

public sealed class DetachedPlaidItem
{
    public int Id { get; set; }
    public Guid UserId { get; set; }
    public required string PlaidItemId { get; set; }
    public required string AccessToken { get; set; }
    public string? InstitutionName { get; set; }
    public DateTime DetachedAtUtc { get; set; }
    public PlaidEnvironment Environment { get; set; } = PlaidEnvironment.Production;
}
