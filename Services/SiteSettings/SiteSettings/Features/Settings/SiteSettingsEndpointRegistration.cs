using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;
using OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetAdminSettings;
using OnlineShop.Services.SiteSettings.Features.Settings.Queries.GetPublicSettings;

namespace OnlineShop.Services.SiteSettings.Features.Settings;

internal static class SiteSettingsEndpointRegistration
{
    internal static IEndpointRouteBuilder MapSiteSettingsCommandEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("api/admin/site-settings").RequireAuthorization("BackOffice");
        admin.MapUpdateSiteSettingsEndpoint();
        return endpoints;
    }

    internal static IEndpointRouteBuilder MapSiteSettingsQueryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("api/admin/site-settings").RequireAuthorization("BackOffice");
        endpoints.MapGetPublicSettingsEndpoint();
        admin.MapGetAdminSettingsEndpoint();
        return endpoints;
    }
}
