using System.Net;
using System.Text;
using OnlineShop.Services.Payments.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class SepVerifyClientTests
{
    private const string ExpectedVerifyEndpoint = "https://sep.shaparak.ir/verifyTxnRandomSessionkey/ipg/VerifyTransaction";

    [Fact]
    public async Task Sends_one_request_through_the_injected_mock_handler_and_returns_received_evidence()
    {
        HttpMethod? method = null;
        Uri? uri = null;
        string? body = null;
        var handler = new StubHandler(async (request, _) =>
        {
            method = request.Method;
            uri = request.RequestUri;
            body = await request.Content!.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, """{"Success":true,"ResultCode":0}""");
        });
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2_147_483_648L);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal(ExpectedVerifyEndpoint, uri?.AbsoluteUri);
        Assert.Contains("\"RefNum\":\"provider-ref-42\"", body, StringComparison.Ordinal);
        Assert.Contains("\"TerminalNumber\":2147483648", body, StringComparison.Ordinal);
        Assert.Equal(SepVerifyAttemptOutcome.ResponseReceived, result.Outcome);
        Assert.Equal(HttpStatusCode.OK, result.HttpStatusCode);
        Assert.Equal(0, result.Response?.ResultCode);
    }

    [Fact]
    public async Task Received_http_error_is_not_classified_as_no_response_or_retryable()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(
            JsonResponse(HttpStatusCode.BadGateway, """{"Success":false,"ResultCode":-104}""")));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.ResponseReceived, result.Outcome);
        Assert.Equal(HttpStatusCode.BadGateway, result.HttpStatusCode);
        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    [Theory]
    [InlineData("not-json", "InvalidJson")]
    [InlineData("{}", "Incomplete")]
    [InlineData("{\"Success\":true,\"ResultCode\":\"0\"}", "InvalidValue")]
    [InlineData("{\"Success\":true,\"ResultCode\":null}", "InvalidValue")]
    public async Task Unreadable_or_incomplete_http_response_is_not_no_response(string json, string expectedError)
    {
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse(HttpStatusCode.OK, json)));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.UnreadableResponse, result.Outcome);
        Assert.Equal(HttpStatusCode.OK, result.HttpStatusCode);
        Assert.Equal(expectedError, result.ParseError?.ToString());
        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    [Fact]
    public async Task Body_read_failure_is_an_unreadable_received_response()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new FailingContent()
        }));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.UnreadableResponse, result.Outcome);
        Assert.Equal(SepVerifyResponseParseError.UnreadableBody, result.ParseError);
        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    [Fact]
    public async Task Transport_failure_is_no_response_and_makes_exactly_one_attempt()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException("synthetic transport failure"));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.NoResponse, result.Outcome);
        Assert.Equal(SepVerifyNoResponseReason.TransportFailure, result.NoResponseReason);
    }

    [Fact]
    public async Task Http_request_exception_with_status_preserves_response_evidence_and_is_not_retryable()
    {
        var handler = new StubHandler((_, _) => throw new HttpRequestException(
            "synthetic HTTP failure", null, HttpStatusCode.BadGateway));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.UnreadableResponse, result.Outcome);
        Assert.Equal(HttpStatusCode.BadGateway, result.HttpStatusCode);
        Assert.Equal(SepVerifyResponseParseError.UnreadableBody, result.ParseError);
        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    [Fact]
    public async Task Timeout_without_caller_cancellation_is_no_response_without_a_second_attempt()
    {
        var handler = new StubHandler((_, _) => throw new TaskCanceledException("synthetic timeout"));
        using var client = new HttpClient(handler);

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.NoResponse, result.Outcome);
        Assert.Equal(SepVerifyNoResponseReason.TimedOut, result.NoResponseReason);
    }

    [Fact]
    public async Task Caller_cancellation_is_distinct_and_passed_to_the_mock_handler()
    {
        var handler = new StubHandler((_, token) => Task.FromCanceled<HttpResponseMessage>(token));
        using var client = new HttpClient(handler);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await SepVerifyClient.SendAsync(client, "provider-ref-42", 2015, cancellation.Token);

        Assert.Equal(1, handler.CallCount);
        Assert.Equal(SepVerifyAttemptOutcome.CallerCancelled, result.Outcome);
    }

    [Fact]
    public async Task Missing_refnum_does_not_send_a_request_or_substitute_resnum()
    {
        var handler = new StubHandler((_, _) => throw new Xunit.Sdk.XunitException("A request must not be sent without RefNum."));
        using var client = new HttpClient(handler);

        await Assert.ThrowsAsync<ArgumentException>(() => SepVerifyClient.SendAsync(client, "", 2015));

        Assert.Equal(0, handler.CallCount);
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(30, 0, true)]
    [InlineData(30, 1, false)]
    [InlineData(-1, 0, false)]
    public void Only_no_response_can_be_retry_eligible_inside_the_fixed_window(int minutes, int seconds, bool expected)
    {
        var noResponse = new SepVerifyAttemptResult(
            SepVerifyAttemptOutcome.NoResponse,
            NoResponseReason: SepVerifyNoResponseReason.TimedOut);

        var actual = SepVerifyRetryPolicy.IsRetryEligible(noResponse, StartedAt, StartedAt.AddMinutes(minutes).AddSeconds(seconds));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("ResponseReceived")]
    [InlineData("UnreadableResponse")]
    [InlineData("CallerCancelled")]
    public void Response_and_cancellation_outcomes_never_enable_retry(string outcomeName)
    {
        var outcome = Enum.Parse<SepVerifyAttemptOutcome>(outcomeName);
        var result = new SepVerifyAttemptResult(outcome);

        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    [Fact]
    public void Incomplete_no_response_classification_is_not_retry_eligible()
    {
        var result = new SepVerifyAttemptResult(SepVerifyAttemptOutcome.NoResponse);

        Assert.False(SepVerifyRetryPolicy.IsRetryEligible(result, StartedAt, StartedAt.AddMinutes(1)));
    }

    private static readonly DateTimeOffset StartedAt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json) =>
        new(statusCode) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send)
        : HttpMessageHandler
    {
        internal int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return send(request, cancellationToken);
        }
    }

    private sealed class FailingContent : HttpContent
    {
        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
            => Task.FromException(new IOException("Synthetic unreadable response."));

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }
    }
}
