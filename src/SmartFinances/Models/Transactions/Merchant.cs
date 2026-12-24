namespace SmartFinances.Models.Transactions;

public class Merchant
{
    public Guid Id { get; set; }
    
    /// Plaid's stable id for the merchant. `null` means the merchant is user-scoped/-generated.
    /// See <see cref="UserId"/>.
    public string? PlaidEntityId { get; set; }
    
    /// The user this merchant corresponds to, if user-scoped. `null` means plaid generated.
    /// See <see cref="PlaidEntityId"/>.
    public Guid? UserId { get; set; }
    
    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    public string? Website { get; set; }
    public string? PfcPrimary { get; set; }
    public string? PfcDetailed { get; set; }
    public string? PhoneNumber { get; set; }
}
