using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;

internal static class UpdateSiteSettingsEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateSiteSettingsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("", UpdateSiteSettingsHandler.HandleAsync)
            .RequireAuthorization("AdminOnly")
            .AddEndpointFilter<ValidationEndpointFilter<UpdateSiteSettingsRequest>>();
        return endpoints;
    }
}
