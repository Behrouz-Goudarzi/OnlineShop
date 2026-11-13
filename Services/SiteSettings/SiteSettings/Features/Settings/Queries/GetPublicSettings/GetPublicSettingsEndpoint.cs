using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetPublicSettings;

internal static class GetPublicSettingsEndpoint
{
    internal static IEndpointRouteBuilder MapGetPublicSettingsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("api/site-settings", GetPublicSettingsHandler.HandleAsync).AllowAnonymous();
        return endpoints;
    }
}
