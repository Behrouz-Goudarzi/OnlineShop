using System.Net;
using OnlineShop.Storefront.Application.State;
namespace OnlineShop.Storefront.Infrastructure.Api;
public sealed class BearerTokenHandler(AuthSession session, SessionRenewalService renewal) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (session.NeedsRenewal(SessionRenewalService.RenewalMargin)) await renewal.RenewAsync(cancellationToken);
        var sentToken = session.AccessToken;
        if (!string.IsNullOrWhiteSpace(sentToken)) request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", sentToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized && sentToken is not null && session.AccessToken == sentToken) session.Clear();
        return response;
    }
}
