using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace OnlineShop.Services.Payments.Infrastructure;

internal enum SepVerifyResultCodeKind
{
    Code0,
    Code2,
    Code5,
    CodeMinus2,
    CodeMinus6,
    CodeMinus104,
    CodeMinus105,
    CodeMinus106,
    Unknown
}

internal enum SepVerifyProviderReportedLabel
{
    ProviderReportedSuccess,
    ProviderReportedDuplicateRequest,
    ProviderReportedReversed,
    ProviderReportedTransactionNotFound,
    ProviderReportedExecutionTimeExpired,
    ProviderReportedTerminalInactive,
    ProviderReportedTerminalNotFound,
    ProviderReportedIpNotAllowed
}

internal enum SepVerifyResponseParseError
{
    InvalidJson,
    UnexpectedShape,
    Incomplete,
    InvalidValue,
    UnreadableBody
}

internal sealed class SepVerifyResponseParseException(SepVerifyResponseParseError error)
    : FormatException($"SEP Verify response is unreadable ({error}).")
{
    internal SepVerifyResponseParseError Error { get; } = error;
}

// Provider fields are evidence only; they do not represent a final payment state.
internal sealed record SepVerifyResponse(bool ProviderSuccess, int ResultCode, SepVerifyResultCodeKind ResultCodeKind);

internal static class SepVerifyContract
{
    internal const string VerifyEndpoint = "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/VerifyTransaction";

    internal static SepVerifyProviderReportedLabel? ToProviderReportedLabel(int resultCode) => resultCode switch
    {
        0 => SepVerifyProviderReportedLabel.ProviderReportedSuccess,
        2 => SepVerifyProviderReportedLabel.ProviderReportedDuplicateRequest,
        5 => SepVerifyProviderReportedLabel.ProviderReportedReversed,
        -2 => SepVerifyProviderReportedLabel.ProviderReportedTransactionNotFound,
        -6 => SepVerifyProviderReportedLabel.ProviderReportedExecutionTimeExpired,
        -104 => SepVerifyProviderReportedLabel.ProviderReportedTerminalInactive,
        -105 => SepVerifyProviderReportedLabel.ProviderReportedTerminalNotFound,
        -106 => SepVerifyProviderReportedLabel.ProviderReportedIpNotAllowed,
        _ => null
    };

    internal static HttpRequestMessage BuildRequest(string refNum, long terminalNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refNum);

        var payload = new SepVerifyRequest(refNum, terminalNumber);
        var json = JsonSerializer.Serialize(payload);
        return new HttpRequestMessage(HttpMethod.Post, VerifyEndpoint)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    internal static SepVerifyResponse ParseResponse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new SepVerifyResponseParseException(SepVerifyResponseParseError.InvalidJson);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException)
        {
            throw new SepVerifyResponseParseException(SepVerifyResponseParseError.InvalidJson);
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                throw new SepVerifyResponseParseException(SepVerifyResponseParseError.UnexpectedShape);

            if (!root.TryGetProperty("Success", out var successElement) ||
                !root.TryGetProperty("ResultCode", out var resultCodeElement))
            {
                throw new SepVerifyResponseParseException(SepVerifyResponseParseError.Incomplete);
            }

            if (successElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                resultCodeElement.ValueKind != JsonValueKind.Number ||
                !resultCodeElement.TryGetInt32(out var resultCode))
            {
                throw new SepVerifyResponseParseException(SepVerifyResponseParseError.InvalidValue);
            }

            return new SepVerifyResponse(successElement.GetBoolean(), resultCode, ClassifyResultCode(resultCode));
        }
    }

    private static SepVerifyResultCodeKind ClassifyResultCode(int resultCode) => resultCode switch
    {
        0 => SepVerifyResultCodeKind.Code0,
        2 => SepVerifyResultCodeKind.Code2,
        5 => SepVerifyResultCodeKind.Code5,
        -2 => SepVerifyResultCodeKind.CodeMinus2,
        -6 => SepVerifyResultCodeKind.CodeMinus6,
        -104 => SepVerifyResultCodeKind.CodeMinus104,
        -105 => SepVerifyResultCodeKind.CodeMinus105,
        -106 => SepVerifyResultCodeKind.CodeMinus106,
        _ => SepVerifyResultCodeKind.Unknown
    };

    private sealed record SepVerifyRequest(
        [property: JsonPropertyName("RefNum")] string RefNum,
        [property: JsonPropertyName("TerminalNumber")] long TerminalNumber);
}
