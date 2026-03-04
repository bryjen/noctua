using System.Text.Json.Serialization;

namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidLinkTokenCreateRequest
{
    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }

    [JsonPropertyName("secret")]
    public required string Secret { get; init; }

    [JsonPropertyName("client_name")]
    public required string ClientName { get; init; }

    [JsonPropertyName("user")]
    public required PlaidLinkUser User { get; init; }

    [JsonPropertyName("products")]
    public required string[] Products { get; init; }

    [JsonPropertyName("country_codes")]
    public required string[] CountryCodes { get; init; }

    [JsonPropertyName("language")]
    public required string Language { get; init; }

    [JsonPropertyName("webhook")]
    public string? Webhook { get; init; }
}

public sealed class PlaidLinkUser
{
    [JsonPropertyName("client_user_id")]
    public required string ClientUserId { get; init; }
}

public sealed class PlaidLinkTokenCreateResponse
{
    [JsonPropertyName("link_token")]
    public required string LinkToken { get; init; }

    [JsonPropertyName("request_id")]
    public required string RequestId { get; init; }
}

public sealed class PlaidPublicTokenExchangeRequest
{
    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }

    [JsonPropertyName("secret")]
    public required string Secret { get; init; }

    [JsonPropertyName("public_token")]
    public required string PublicToken { get; init; }
}

public sealed class PlaidPublicTokenExchangeResponse
{
    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("item_id")]
    public required string ItemId { get; init; }

    [JsonPropertyName("request_id")]
    public required string RequestId { get; init; }
}

public sealed class PlaidTransactionsSyncRequest
{
    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }

    [JsonPropertyName("secret")]
    public required string Secret { get; init; }

    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }

    [JsonPropertyName("cursor")]
    public string? Cursor { get; init; }

    [JsonPropertyName("count")]
    public int Count { get; init; } = 100;
}

public sealed class PlaidSyncResponse
{
    [JsonPropertyName("added")]
    public List<PlaidTransactionDto> Added { get; init; } = [];

    [JsonPropertyName("modified")]
    public List<PlaidTransactionDto> Modified { get; init; } = [];

    [JsonPropertyName("removed")]
    public List<PlaidRemovedTransactionDto> Removed { get; init; } = [];

    [JsonPropertyName("has_more")]
    public bool HasMore { get; init; }

    [JsonPropertyName("next_cursor")]
    public required string NextCursor { get; init; }

    [JsonPropertyName("request_id")]
    public required string RequestId { get; init; }
}

public sealed class PlaidTransactionDto
{
    [JsonPropertyName("transaction_id")]
    public required string TransactionId { get; init; }

    [JsonPropertyName("account_id")]
    public required string AccountId { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }

    [JsonPropertyName("pending")]
    public bool Pending { get; init; }

    [JsonPropertyName("date")]
    public DateOnly Date { get; init; }

    [JsonPropertyName("datetime")]
    public DateTime? DateTime { get; init; }

    [JsonPropertyName("authorized_datetime")]
    public DateTime? AuthorizedDateTime { get; init; }

    [JsonPropertyName("merchant_name")]
    public string? MerchantName { get; init; }

    [JsonPropertyName("personal_finance_category")]
    public PlaidPersonalFinanceCategory? PersonalFinanceCategory { get; init; }
}

public sealed class PlaidPersonalFinanceCategory
{
    [JsonPropertyName("primary")]
    public string? Primary { get; init; }

    [JsonPropertyName("detailed")]
    public string? Detailed { get; init; }
}

public sealed class PlaidRemovedTransactionDto
{
    [JsonPropertyName("transaction_id")]
    public required string TransactionId { get; init; }
}

public sealed class PlaidErrorResponse
{
    [JsonPropertyName("error_type")]
    public string? ErrorType { get; init; }

    [JsonPropertyName("error_code")]
    public string? ErrorCode { get; init; }

    [JsonPropertyName("error_message")]
    public string? ErrorMessage { get; init; }

    [JsonPropertyName("request_id")]
    public string? RequestId { get; init; }
}

public sealed record PlaidExchangeResult(string AccessToken, string ItemId);

public sealed class PlaidAccountsGetRequest
{
    [JsonPropertyName("client_id")]
    public required string ClientId { get; init; }

    [JsonPropertyName("secret")]
    public required string Secret { get; init; }

    [JsonPropertyName("access_token")]
    public required string AccessToken { get; init; }
}

public sealed class PlaidAccountsGetResponse
{
    [JsonPropertyName("accounts")]
    public List<PlaidAccountDto> Accounts { get; init; } = [];

    [JsonPropertyName("request_id")]
    public required string RequestId { get; init; }
}

public sealed class PlaidAccountDto
{
    [JsonPropertyName("account_id")]
    public required string AccountId { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("official_name")]
    public string? OfficialName { get; init; }

    [JsonPropertyName("mask")]
    public string? Mask { get; init; }

    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("subtype")]
    public string? Subtype { get; init; }

    [JsonPropertyName("balances")]
    public PlaidAccountBalances Balances { get; init; } = new();
}

public sealed class PlaidAccountBalances
{
    [JsonPropertyName("current")]
    public decimal? Current { get; init; }

    [JsonPropertyName("available")]
    public decimal? Available { get; init; }

    [JsonPropertyName("iso_currency_code")]
    public string? IsoCurrencyCode { get; init; }
}
