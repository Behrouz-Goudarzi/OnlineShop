using System.Numerics;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class SepCallbackContractTests
{
    public static TheoryData<string, string> MissingRequiredFields => new()
    {
        { "State", nameof(SepCallbackParseError.MissingRequiredField) },
        { "ResNum", nameof(SepCallbackParseError.MissingRequiredField) },
        { "Amount", nameof(SepCallbackParseError.MissingRequiredField) }
    };

    public static TheoryData<string, string> NullRequiredFields => new()
    {
        { "State", nameof(SepCallbackParseError.NullRequiredField) },
        { "ResNum", nameof(SepCallbackParseError.NullRequiredField) },
        { "Amount", nameof(SepCallbackParseError.NullRequiredField) }
    };

    [Theory]
    [MemberData(nameof(MissingRequiredFields))]
    public void Missing_required_fields_return_a_typed_error_without_echoing_input(string field, string expectedError)
    {
        var fields = ValidFields();
        fields.Remove(field);

        var exception = Assert.Throws<SepCallbackParseException>(() => SepCallbackContract.Parse(fields));

        Assert.Equal(expectedError, exception.Error.ToString());
        Assert.Equal(field, exception.FieldName);
        Assert.DoesNotContain("sensitive", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [MemberData(nameof(NullRequiredFields))]
    public void Null_required_fields_return_a_typed_error(string field, string expectedError)
    {
        var fields = ValidFields();
        fields[field] = null;

        var exception = Assert.Throws<SepCallbackParseException>(() => SepCallbackContract.Parse(fields));

        Assert.Equal(expectedError, exception.Error.ToString());
        Assert.Equal(field, exception.FieldName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.5")]
    [InlineData("1e3")]
    [InlineData("1,000")]
    [InlineData(" 1000")]
    [InlineData("+")]
    [InlineData("۱۲۳")]
    public void Amount_must_be_a_signed_ascii_decimal_integer(string amount)
    {
        var fields = ValidFields();
        fields["Amount"] = amount;

        var exception = Assert.Throws<SepCallbackParseException>(() => SepCallbackContract.Parse(fields));

        Assert.Equal(SepCallbackParseError.MalformedAmount, exception.Error);
        Assert.Equal("Amount", exception.FieldName);
        if (amount.Length > 0) Assert.DoesNotContain(amount, exception.Message);
    }

    [Fact]
    public void Parses_an_integer_larger_than_int64_without_overflow()
    {
        const string amount = "92233720368547758081234567890";
        var fields = ValidFields();
        fields["Amount"] = amount;

        var callback = SepCallbackContract.Parse(fields);

        Assert.Equal(BigInteger.Parse(amount), callback.Amount);
    }

    [Fact]
    public void Matching_state_reference_and_amount_is_eligible_without_refnum_or_status()
    {
        var callback = SepCallbackContract.Parse(ValidFields());

        Assert.Null(callback.RefNum);
        Assert.Null(callback.Status);
        Assert.True(SepCallbackContract.IsEligibleOffline(callback, "attempt-42", new BigInteger(150_000)));
    }

    [Fact]
    public void Empty_callback_reference_is_never_eligible_even_when_expected_reference_is_empty()
    {
        var fields = ValidFields();
        fields["ResNum"] = "";
        var callback = SepCallbackContract.Parse(fields);

        Assert.False(SepCallbackContract.IsEligibleOffline(callback, "attempt-42", new BigInteger(150_000)));
        Assert.False(SepCallbackContract.IsEligibleOffline(callback, "", new BigInteger(150_000)));
    }

    [Fact]
    public void Status_and_wage_do_not_change_offline_eligibility()
    {
        var firstFields = ValidFields();
        var secondFields = ValidFields();
        secondFields["Status"] = "anything-uninterpreted";
        secondFields["Wage"] = "not-evaluated";

        var first = SepCallbackContract.Parse(firstFields);
        var second = SepCallbackContract.Parse(secondFields);

        Assert.True(SepCallbackContract.IsEligibleOffline(first, "attempt-42", new BigInteger(150_000)));
        Assert.True(SepCallbackContract.IsEligibleOffline(second, "attempt-42", new BigInteger(150_000)));
    }

    [Theory]
    [InlineData("FAILED", "attempt-42", 150_000)]
    [InlineData("OK", "another-attempt", 150_000)]
    [InlineData("OK", "", 150_000)]
    [InlineData("OK", "attempt-42", 150_001)]
    public void State_reference_or_exact_amount_mismatch_is_not_eligible(string state, string expectedResNum, long expectedAmount)
    {
        var fields = ValidFields();
        fields["State"] = state;
        var callback = SepCallbackContract.Parse(fields);

        Assert.False(SepCallbackContract.IsEligibleOffline(callback, expectedResNum, new BigInteger(expectedAmount)));
    }

    [Fact]
    public void Preserves_trace_leading_zeroes_and_keeps_mid_separate_from_terminal_id()
    {
        var fields = ValidFields();
        fields["TraceNo"] = "000042";
        fields["TerminalId"] = "terminal-value";
        fields["MID"] = "merchant-value";

        var callback = SepCallbackContract.Parse(fields);

        Assert.Equal("000042", callback.TraceNo);
        Assert.Equal("terminal-value", callback.TerminalId);
        Assert.Equal("merchant-value", callback.MID);
        Assert.Null(callback.RefNum);
    }

    [Fact]
    public void Preserves_optional_callback_text_fields_and_does_not_retain_secure_pan()
    {
        var fields = ValidFields();
        fields["Token"] = "token-text";
        fields["RefNum"] = "reference-text";
        fields["TraceNo"] = "trace-text";
        fields["Status"] = "status-text";
        fields["TerminalId"] = "terminal-text";
        fields["MID"] = "merchant-text";
        fields["Rrn"] = "rrn-text";
        fields["Wage"] = "wage-text";
        fields["AffectiveAmount"] = "affective-text";
        fields["SecurePan"] = null;

        var callback = SepCallbackContract.Parse(fields);

        Assert.Equal("token-text", callback.Token);
        Assert.Equal("reference-text", callback.RefNum);
        Assert.Equal("trace-text", callback.TraceNo);
        Assert.Equal("status-text", callback.Status);
        Assert.Equal("terminal-text", callback.TerminalId);
        Assert.Equal("merchant-text", callback.MID);
        Assert.Equal("rrn-text", callback.Rrn);
        Assert.Equal("wage-text", callback.Wage);
        Assert.Equal("affective-text", callback.AffectiveAmount);
        Assert.DoesNotContain(typeof(SepCallback).GetProperties(), property => property.Name == "SecurePan");
    }

    private static Dictionary<string, string?> ValidFields() => new(StringComparer.Ordinal)
    {
        ["State"] = "OK",
        ["ResNum"] = "attempt-42",
        ["Amount"] = "150000"
    };
}
