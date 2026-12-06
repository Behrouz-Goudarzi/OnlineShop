using System.Globalization;
using System.Numerics;

namespace OnlineShop.Services.Payments.Infrastructure;

internal sealed record SepCallback(
    string? Token,
    string ResNum,
    string? RefNum,
    string? TraceNo,
    string State,
    string? Status,
    string? TerminalId,
    string? MID,
    string? Rrn,
    BigInteger Amount,
    string? Wage,
    string? AffectiveAmount);

internal enum SepCallbackParseError
{
    MissingRequiredField,
    NullRequiredField,
    MalformedAmount
}

internal sealed class SepCallbackParseException(SepCallbackParseError error, string fieldName)
    : FormatException($"SEP callback field '{fieldName}' is invalid ({error}).")
{
    internal SepCallbackParseError Error { get; } = error;
    internal string FieldName { get; } = fieldName;
}

internal static class SepCallbackContract
{
    // SecurePan is deliberately ignored at the input boundary and is never retained.
    internal static SepCallback Parse(IReadOnlyDictionary<string, string?> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var state = RequiredText(fields, "State");
        var resNum = RequiredText(fields, "ResNum");
        var amountText = RequiredText(fields, "Amount");
        if (!IsSignedAsciiInteger(amountText) ||
            !BigInteger.TryParse(amountText, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var amount))
        {
            throw new SepCallbackParseException(SepCallbackParseError.MalformedAmount, "Amount");
        }

        return new SepCallback(
            OptionalText(fields, "Token"),
            resNum,
            OptionalText(fields, "RefNum"),
            OptionalText(fields, "TraceNo"),
            state,
            OptionalText(fields, "Status"),
            OptionalText(fields, "TerminalId"),
            OptionalText(fields, "MID"),
            OptionalText(fields, "Rrn"),
            amount,
            OptionalText(fields, "Wage"),
            OptionalText(fields, "AffectiveAmount"));
    }

    internal static bool IsEligibleOffline(SepCallback callback, string expectedResNum, BigInteger expectedAmount)
    {
        ArgumentNullException.ThrowIfNull(callback);
        ArgumentNullException.ThrowIfNull(expectedResNum);

        return callback.State == "OK" &&
               callback.ResNum.Length > 0 &&
               string.Equals(callback.ResNum, expectedResNum, StringComparison.Ordinal) &&
               callback.Amount == expectedAmount;
    }

    private static string RequiredText(IReadOnlyDictionary<string, string?> fields, string fieldName)
    {
        if (!fields.TryGetValue(fieldName, out var value))
            throw new SepCallbackParseException(SepCallbackParseError.MissingRequiredField, fieldName);
        return value ?? throw new SepCallbackParseException(SepCallbackParseError.NullRequiredField, fieldName);
    }

    private static string? OptionalText(IReadOnlyDictionary<string, string?> fields, string fieldName)
        => fields.TryGetValue(fieldName, out var value) ? value : null;

    private static bool IsSignedAsciiInteger(string value)
    {
        if (value.Length == 0) return false;

        var firstDigit = value[0] is '+' or '-' ? 1 : 0;
        if (firstDigit == value.Length) return false;

        for (var index = firstDigit; index < value.Length; index++)
        {
            if (value[index] is < '0' or > '9') return false;
        }

        return true;
    }
}
