using OnlineShop.Storefront.Application.State;
namespace OnlineShop.Storefront.Infrastructure.Api;
public sealed class BearerTokenHandler(AuthSession session) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(session.AccessToken)) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", session.AccessToken);
        return base.SendAsync(request, cancellationToken);
    }
}
