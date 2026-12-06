using System.Text.Json;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class SepVerifyContractTests
{
    private const string ExpectedVerifyEndpoint = "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/VerifyTransaction";

    [Fact]
    public async Task Builds_one_post_contract_with_string_refnum_and_int64_terminal_number()
    {
        const long terminalNumber = 2_147_483_648L;
        using var request = SepVerifyContract.BuildRequest("provider-ref-42", terminalNumber);

        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(ExpectedVerifyEndpoint, request.RequestUri?.AbsoluteUri);
        Assert.Equal("application/json", request.Content?.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.Equal("provider-ref-42", root.GetProperty("RefNum").GetString());
        Assert.Equal(JsonValueKind.Number, root.GetProperty("TerminalNumber").ValueKind);
        Assert.Equal(terminalNumber, root.GetProperty("TerminalNumber").GetInt64());
        Assert.False(root.TryGetProperty("ResNum", out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Does_not_build_verify_request_without_refnum(string refNum)
    {
        Assert.Throws<ArgumentException>(() => SepVerifyContract.BuildRequest(refNum, 2015));
    }

    [Theory]
    [InlineData(0, "Code0")]
    [InlineData(2, "Code2")]
    [InlineData(5, "Code5")]
    [InlineData(-2, "CodeMinus2")]
    [InlineData(-6, "CodeMinus6")]
    [InlineData(-104, "CodeMinus104")]
    [InlineData(-105, "CodeMinus105")]
    [InlineData(-106, "CodeMinus106")]
    public void Keeps_documented_result_codes_distinct(int resultCode, string expectedKind)
    {
        var response = SepVerifyContract.ParseResponse(ResponseJson(resultCode));

        Assert.Equal(resultCode, response.ResultCode);
        Assert.Equal(expectedKind, response.ResultCodeKind.ToString());
        Assert.True(response.ProviderSuccess);
    }

    [Theory]
    [InlineData(0, nameof(SepVerifyProviderReportedLabel.ProviderReportedSuccess))]
    [InlineData(2, nameof(SepVerifyProviderReportedLabel.ProviderReportedDuplicateRequest))]
    [InlineData(5, nameof(SepVerifyProviderReportedLabel.ProviderReportedReversed))]
    [InlineData(-2, nameof(SepVerifyProviderReportedLabel.ProviderReportedTransactionNotFound))]
    [InlineData(-6, nameof(SepVerifyProviderReportedLabel.ProviderReportedExecutionTimeExpired))]
    [InlineData(-104, nameof(SepVerifyProviderReportedLabel.ProviderReportedTerminalInactive))]
    [InlineData(-105, nameof(SepVerifyProviderReportedLabel.ProviderReportedTerminalNotFound))]
    [InlineData(-106, nameof(SepVerifyProviderReportedLabel.ProviderReportedIpNotAllowed))]
    public void Maps_known_result_codes_to_provider_reported_labels(
        int resultCode,
        string expectedLabel)
    {
        Assert.Equal(expectedLabel, SepVerifyContract.ToProviderReportedLabel(resultCode)?.ToString());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    [InlineData(-107)]
    [InlineData(-116)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void Returns_null_label_for_result_codes_outside_the_approved_matrix(int resultCode)
    {
        Assert.Null(SepVerifyContract.ToProviderReportedLabel(resultCode));
    }

    [Fact]
    public void Preserves_unknown_result_code_as_unknown_without_final_payment_state()
    {
        const int unknownCode = 37;
        var response = SepVerifyContract.ParseResponse(ResponseJson(unknownCode));

        Assert.Equal(unknownCode, response.ResultCode);
        Assert.Equal("Unknown", response.ResultCodeKind.ToString());
        Assert.DoesNotContain(typeof(SepVerifyResponse).GetProperties(), property =>
            property.Name is "Paid" or "PaymentStatus" or "SettlementStatus" or "Amount" or "OriginalAmount" or "OrginalAmount");
    }

    [Fact]
    public void Conflicting_amount_spellings_and_identifiers_do_not_select_or_match_a_payment_amount()
    {
        const string json = """{"Success":true,"ResultCode":0,"TransactionDetail":{"OrginalAmount":100,"OriginalAmount":999,"RefNum":"different-ref","TerminalNumber":9999}}""";

        var response = SepVerifyContract.ParseResponse(json);

        Assert.True(response.ProviderSuccess);
        Assert.Equal(0, response.ResultCode);
        Assert.DoesNotContain(typeof(SepVerifyResponse).GetProperties(), property =>
            property.Name is "OrginalAmount" or "OriginalAmount" or "RefNum" or "TerminalNumber");
    }

    [Theory]
    [InlineData("{}", "Incomplete")]
    [InlineData("{\"Success\":true}", "Incomplete")]
    [InlineData("{\"Success\":\"true\",\"ResultCode\":0}", "InvalidValue")]
    [InlineData("{\"Success\":true,\"ResultCode\":\"0\"}", "InvalidValue")]
    [InlineData("{\"Success\":true,\"ResultCode\":null}", "InvalidValue")]
    [InlineData("[]", "UnexpectedShape")]
    [InlineData("not-json", "InvalidJson")]
    public void Distinguishes_incomplete_unexpected_and_unreadable_responses(string json, string expectedError)
    {
        var exception = Assert.Throws<SepVerifyResponseParseException>(() => SepVerifyContract.ParseResponse(json));

        Assert.Equal(expectedError, exception.Error.ToString());
        Assert.DoesNotContain(json, exception.Message);
    }

    private static string ResponseJson(int resultCode) =>
        $$"""{"Success":true,"ResultCode":{{resultCode}}}""";
}
