using System.Net;
using System.Net.Http.Headers;
using OnlineShop.Storefront.Application.State;
namespace OnlineShop.Storefront.Infrastructure.Api;
public sealed class BearerTokenHandler(AuthSession session, SessionRenewalService renewal) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (session.NeedsRenewal(SessionRenewalService.RenewalMargin)) await renewal.RenewAsync(cancellationToken);
        var sentToken = session.AccessToken;
        var body = await BufferAsync(request, cancellationToken);
        Apply(request, sentToken);

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || sentToken is null || session.AccessToken != sentToken) return response;

        // The token expired between the proactive check and the call. Refresh once and replay the
        // request so a page reload or a long idle period does not silently drop the user.
        response.Dispose();
        var renewed = await renewal.RenewAsync(true, cancellationToken);
        var retry = Clone(request, body);
        Apply(retry, renewed ? session.AccessToken : null);
        var retried = await base.SendAsync(retry, cancellationToken);
        if (!renewed || retried.StatusCode == HttpStatusCode.Unauthorized) session.Clear();
        return retried;
    }

    private static void Apply(HttpRequestMessage request, string? token)
    {
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    /// <summary>Reads the request body once so the same payload can be replayed after a refresh.</summary>
    private static async Task<byte[]?> BufferAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Content is null) return null;
        var body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
        var buffered = new ByteArrayContent(body);
        foreach (var header in request.Content.Headers) buffered.Headers.TryAddWithoutValidation(header.Key, header.Value);
        request.Content = buffered;
        return body;
    }

    private static HttpRequestMessage Clone(HttpRequestMessage request, byte[]? body)
    {
        var clone = new HttpRequestMessage(request.Method, request.RequestUri) { Version = request.Version };
        foreach (var header in request.Headers) clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
        if (body is not null)
        {
            var content = new ByteArrayContent(body);
            foreach (var header in request.Content!.Headers) content.Headers.TryAddWithoutValidation(header.Key, header.Value);
            clone.Content = content;
        }
        return clone;
    }
}
