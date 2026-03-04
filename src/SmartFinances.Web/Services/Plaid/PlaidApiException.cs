namespace SmartFinances.Web.Services.Plaid;

public sealed class PlaidApiException(string message, string? errorType, string? errorCode, string? requestId)
    : Exception(message)
{
    public string? ErrorType { get; } = errorType;
    public string? ErrorCode { get; } = errorCode;
    public string? RequestId { get; } = requestId;
}
