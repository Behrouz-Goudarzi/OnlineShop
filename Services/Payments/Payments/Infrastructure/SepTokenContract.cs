using System.Text.Json;
using System.Text.Json.Serialization;

namespace OnlineShop.Services.Payments.Infrastructure;

internal sealed record SepTokenRequest(
    [property: JsonPropertyName("action")] string Action,
    [property: JsonPropertyName("TerminalId")] string TerminalId,
    [property: JsonPropertyName("Amount")] long Amount,
    [property: JsonPropertyName("ResNum")] string ResNum,
    [property: JsonPropertyName("RedirectUrl")] string RedirectUrl);

internal sealed record SepTokenRedirect(string Method, string Destination, string FieldName, string Value);

internal static class SepTokenContract
{
    internal const string TokenMethod = "POST";
    internal const string TokenEndpoint = "https://sep.shaparak.ir/onlinepg/onlinepg";
    private const string TokenAction = "token";
    private const string RedirectPostDestination = "https://sep.shaparak.ir/OnlinePG/OnlinePG";
    private const string RedirectPostField = "Token";
    private const int MaximumRedirectUrlLength = 2083;

    internal static SepTokenRequest BuildRequest(string terminalId, decimal amountRial, string resNum,
        string redirectUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(terminalId);
        ArgumentException.ThrowIfNullOrWhiteSpace(resNum);
        ArgumentException.ThrowIfNullOrWhiteSpace(redirectUrl);

        if (amountRial <= 0 || decimal.Truncate(amountRial) != amountRial || amountRial > long.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(amountRial), "SEP amount must be a positive whole Rial value.");
        if (redirectUrl.Length > MaximumRedirectUrlLength)
            throw new ArgumentOutOfRangeException(nameof(redirectUrl), "SEP redirect URL exceeds the documented limit.");

        return new SepTokenRequest(TokenAction, terminalId, decimal.ToInt64(amountRial), resNum, redirectUrl);
    }

    internal static SepTokenRedirect? TryCreateRedirect(string? responseJson)
    {
        if (string.IsNullOrWhiteSpace(responseJson)) return null;

        SepTokenResponse? response;
        try
        {
            response = JsonSerializer.Deserialize<SepTokenResponse>(responseJson);
        }
        catch (JsonException)
        {
            return null;
        }

        if (response?.Status != 1 || string.IsNullOrWhiteSpace(response.Token)) return null;
        return new SepTokenRedirect("POST", RedirectPostDestination, RedirectPostField, response.Token);
    }

    private sealed record SepTokenResponse(
        [property: JsonPropertyName("status")] int Status,
        [property: JsonPropertyName("token")] string? Token,
        [property: JsonPropertyName("errorCode")] string? ErrorCode,
        [property: JsonPropertyName("errorDesc")] string? ErrorDesc);
}
