using System.Text.Json;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class SepTokenContractTests
{
    [Fact]
    public void Builds_the_documented_token_request_shape_without_optional_fields()
    {
        Assert.Equal("POST", SepTokenContract.TokenMethod);
        Assert.Equal("https://sep.shaparak.ir/onlinepg/onlinepg", SepTokenContract.TokenEndpoint);

        var request = SepTokenContract.BuildRequest(
            "terminal-test", 150_000m, "order-ref-42", "https://merchant.example/receipt");
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(request));
        var root = json.RootElement;

        Assert.Equal("token", root.GetProperty("action").GetString());
        Assert.Equal("terminal-test", root.GetProperty("TerminalId").GetString());
        Assert.Equal(JsonValueKind.Number, root.GetProperty("Amount").ValueKind);
        Assert.Equal(150_000L, root.GetProperty("Amount").GetInt64());
        Assert.Equal("order-ref-42", root.GetProperty("ResNum").GetString());
        // The JSON example on p. 8 spells this RedirectUrl; the annex table on p. 23 spells it RedirectURL.
        // This offline fixture follows the example spelling and does not establish PSP acceptance.
        Assert.Equal("https://merchant.example/receipt", root.GetProperty("RedirectUrl").GetString());
        Assert.False(root.TryGetProperty("CellNumber", out _));
        Assert.False(root.TryGetProperty("TokenExpiryInMin", out _));
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    [InlineData(150_000.5d)]
    public void Rejects_non_positive_or_fractional_rial_amounts_before_any_transport(double amount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SepTokenContract.BuildRequest(
            "terminal-test", (decimal)amount, "order-ref-42", "https://merchant.example/receipt"));
    }

    [Fact]
    public void Preserves_the_supplied_resnum_without_generating_a_new_reference()
    {
        const string resNum = "INV-20261206-42";

        var first = SepTokenContract.BuildRequest(
            "terminal-test", 150_000m, resNum, "https://merchant.example/receipt");
        var replay = SepTokenContract.BuildRequest(
            "terminal-test", 150_000m, resNum, "https://merchant.example/receipt");

        Assert.Equal(resNum, first.ResNum);
        Assert.Equal(first.ResNum, replay.ResNum);
    }

    [Fact]
    public void Only_success_with_a_non_empty_token_describes_the_documented_post_redirect()
    {
        var redirect = SepTokenContract.TryCreateRedirect("""{"status":1,"token":"TOKEN-42"}""");

        Assert.NotNull(redirect);
        Assert.Equal("POST", redirect.Method);
        Assert.Equal("https://sep.shaparak.ir/OnlinePG/OnlinePG", redirect.Destination);
        Assert.Equal("Token", redirect.FieldName);
        Assert.Equal("TOKEN-42", redirect.Value);
    }

    [Theory]
    [InlineData("""{"status":-1,"errorCode":"5","errorDesc":"invalid"}""")]
    [InlineData("""{"status":1}""")]
    [InlineData("""{"status":1,"token":""}""")]
    [InlineData("""{"status":2,"token":"TOKEN-42"}""")]
    [InlineData("not-json")]
    public void Error_unknown_incomplete_or_unreadable_token_responses_do_not_create_a_redirect(string response)
    {
        Assert.Null(SepTokenContract.TryCreateRedirect(response));
    }
}
