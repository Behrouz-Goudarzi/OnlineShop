using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetAdminSettings;

internal static class GetAdminSettingsEndpoint
{
    internal static IEndpointRouteBuilder MapGetAdminSettingsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("", GetAdminSettingsHandler.HandleAsync);
        return endpoints;
    }
}
