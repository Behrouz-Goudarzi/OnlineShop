using System.Net;
using System.Net.Http;

namespace OnlineShop.Services.Payments.Infrastructure;

internal enum SepVerifyAttemptOutcome
{
    ResponseReceived,
    UnreadableResponse,
    NoResponse,
    CallerCancelled
}

internal enum SepVerifyNoResponseReason
{
    TransportFailure,
    TimedOut
}

internal sealed record SepVerifyAttemptResult(
    SepVerifyAttemptOutcome Outcome,
    HttpStatusCode? HttpStatusCode = null,
    SepVerifyResponse? Response = null,
    SepVerifyResponseParseError? ParseError = null,
    SepVerifyNoResponseReason? NoResponseReason = null);

internal static class SepVerifyClient
{
    internal static async Task<SepVerifyAttemptResult> SendAsync(
        HttpClient client,
        string refNum,
        long terminalNumber,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(client);

        using var request = SepVerifyContract.BuildRequest(refNum, terminalNumber);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return new SepVerifyAttemptResult(SepVerifyAttemptOutcome.CallerCancelled);
        }
        catch (OperationCanceledException)
        {
            return new SepVerifyAttemptResult(
                SepVerifyAttemptOutcome.NoResponse,
                NoResponseReason: SepVerifyNoResponseReason.TimedOut);
        }
        catch (HttpRequestException exception) when (exception.StatusCode is { } statusCode)
        {
            return new SepVerifyAttemptResult(
                SepVerifyAttemptOutcome.UnreadableResponse,
                HttpStatusCode: statusCode,
                ParseError: SepVerifyResponseParseError.UnreadableBody);
        }
        catch (HttpRequestException)
        {
            return new SepVerifyAttemptResult(
                SepVerifyAttemptOutcome.NoResponse,
                NoResponseReason: SepVerifyNoResponseReason.TransportFailure);
        }

        using (response)
        {
            string responseJson;
            try
            {
                responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return new SepVerifyAttemptResult(
                    SepVerifyAttemptOutcome.CallerCancelled,
                    HttpStatusCode: response.StatusCode);
            }
            catch (Exception error) when (error is HttpRequestException or IOException or OperationCanceledException)
            {
                return new SepVerifyAttemptResult(
                    SepVerifyAttemptOutcome.UnreadableResponse,
                    HttpStatusCode: response.StatusCode,
                    ParseError: SepVerifyResponseParseError.UnreadableBody);
            }

            try
            {
                var parsedResponse = SepVerifyContract.ParseResponse(responseJson);
                return new SepVerifyAttemptResult(
                    SepVerifyAttemptOutcome.ResponseReceived,
                    HttpStatusCode: response.StatusCode,
                    Response: parsedResponse);
            }
            catch (SepVerifyResponseParseException exception)
            {
                return new SepVerifyAttemptResult(
                    SepVerifyAttemptOutcome.UnreadableResponse,
                    HttpStatusCode: response.StatusCode,
                    ParseError: exception.Error);
            }
        }
    }
}
