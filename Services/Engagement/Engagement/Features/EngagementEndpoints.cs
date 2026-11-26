using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Engagement.Features.Comments;
using OnlineShop.Services.Engagement.Features.Contact;
using OnlineShop.Services.Engagement.Features.Favorites;

namespace OnlineShop.Services.Engagement.Features;

internal static class EngagementEndpoints
{
    public static IEndpointRouteBuilder MapEngagementFeatureEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapFavoriteEndpoints();
        endpoints.MapCommentEndpoints();
        endpoints.MapContactEndpoints();
        return endpoints;
    }
}
