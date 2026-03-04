namespace SmartFinances.Web.Services.Plaid;

public interface IPlaidClient
{
    Task<string> CreateLinkTokenAsync(string userId, CancellationToken cancellationToken = default);
    Task<PlaidExchangeResult> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken = default);
    Task<PlaidSyncResponse> SyncTransactionsAsync(string accessToken, string? cursor, CancellationToken cancellationToken = default);
    Task<List<PlaidAccountDto>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken = default);
}
