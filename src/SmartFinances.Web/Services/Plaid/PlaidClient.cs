using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidClient(HttpClient httpClient, IOptions<PlaidOptions> options) : IPlaidClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly PlaidOptions _options = options.Value;

    public async Task<string> CreateLinkTokenAsync(string userId, CancellationToken cancellationToken = default)
    {
        EnsureOptionsConfigured();

        var request = new PlaidLinkTokenCreateRequest
        {
            ClientId = _options.ClientId,
            Secret = _options.Secret,
            ClientName = _options.ClientName,
            User = new PlaidLinkUser { ClientUserId = userId },
            Products = ["transactions"],
            CountryCodes = _options.CountryCodes,
            Language = _options.Language,
            Webhook = _options.Webhook,
        };

        var response = await PostAsync<PlaidLinkTokenCreateRequest, PlaidLinkTokenCreateResponse>(
            "/link/token/create",
            request,
            cancellationToken);

        return response.LinkToken;
    }

    public async Task<PlaidExchangeResult> ExchangePublicTokenAsync(string publicToken, CancellationToken cancellationToken = default)
    {
        EnsureOptionsConfigured();

        var request = new PlaidPublicTokenExchangeRequest
        {
            ClientId = _options.ClientId,
            Secret = _options.Secret,
            PublicToken = publicToken,
        };

        var response = await PostAsync<PlaidPublicTokenExchangeRequest, PlaidPublicTokenExchangeResponse>(
            "/item/public_token/exchange",
            request,
            cancellationToken);

        return new PlaidExchangeResult(response.AccessToken, response.ItemId);
    }

    public Task<PlaidSyncResponse> SyncTransactionsAsync(string accessToken, string? cursor, CancellationToken cancellationToken = default)
    {
        EnsureOptionsConfigured();

        var request = new PlaidTransactionsSyncRequest
        {
            ClientId = _options.ClientId,
            Secret = _options.Secret,
            AccessToken = accessToken,
            Cursor = cursor,
            Count = 100,
        };

        return PostAsync<PlaidTransactionsSyncRequest, PlaidSyncResponse>(
            "/transactions/sync",
            request,
            cancellationToken);
    }

    public async Task<List<PlaidAccountDto>> GetAccountsAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        EnsureOptionsConfigured();

        var request = new PlaidAccountsGetRequest
        {
            ClientId = _options.ClientId,
            Secret = _options.Secret,
            AccessToken = accessToken,
        };

        var response = await PostAsync<PlaidAccountsGetRequest, PlaidAccountsGetResponse>(
            "/accounts/get",
            request,
            cancellationToken);

        return response.Accounts;
    }

    private async Task<TResponse> PostAsync<TRequest, TResponse>(
        string path,
        TRequest request,
        CancellationToken cancellationToken)
    {
        ConfigureBaseAddress();

        using var response = await _httpClient.PostAsJsonAsync(path, request, cancellationToken);
        var content = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var error = TryDeserialize<PlaidErrorResponse>(content);
            var message = error?.ErrorMessage
                ?? $"Plaid API call failed ({(int)response.StatusCode} {response.ReasonPhrase}).";

            throw new PlaidApiException(message, error?.ErrorType, error?.ErrorCode, error?.RequestId);
        }

        var result = TryDeserialize<TResponse>(content);
        if (result is null)
            throw new PlaidApiException("Plaid API returned an empty response body.", null, null, null);

        return result;
    }

    private void ConfigureBaseAddress()
    {
        var environment = _options.Environment.Trim().ToLowerInvariant();
        var baseUri = environment switch
        {
            "sandbox" => "https://sandbox.plaid.com",
            "production" => "https://production.plaid.com",
            _ => throw new InvalidOperationException($"Unsupported Plaid environment '{_options.Environment}'. Use 'sandbox' or 'production'."),
        };

        if (_httpClient.BaseAddress is null || !string.Equals(_httpClient.BaseAddress.AbsoluteUri.TrimEnd('/'), baseUri, StringComparison.OrdinalIgnoreCase))
            _httpClient.BaseAddress = new Uri(baseUri);
    }

    private void EnsureOptionsConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.ClientId) || string.IsNullOrWhiteSpace(_options.Secret))
            throw new InvalidOperationException("Plaid is not configured. Set Plaid:ClientId and Plaid:Secret.");

        if (_options.CountryCodes is null || _options.CountryCodes.Length == 0)
            throw new InvalidOperationException("Plaid must have at least one country code configured.");
    }

    private static T? TryDeserialize<T>(string json)
    {
        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<T>(json);
        }
        catch
        {
            return default;
        }
    }
}
