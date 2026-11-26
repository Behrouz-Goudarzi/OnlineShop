using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Content.Features.Pages.Commands.ChangePageStatus;
using OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;
using OnlineShop.Services.Content.Features.Pages.Commands.UpdatePage;
using OnlineShop.Services.Content.Features.Pages.Queries.GetArticles;
using OnlineShop.Services.Content.Features.Pages.Queries.GetPage;
using OnlineShop.Services.Content.Features.Pages.Queries.GetPlacement;
using OnlineShop.Services.Content.Features.Pages.Queries.ListPages;
using OnlineShop.Services.Content.Features.Stories.Commands;
using OnlineShop.Services.Content.Features.Stories.Queries;

namespace OnlineShop.Services.Content.Features;

internal static class ContentEndpointRegistration
{
    internal static IEndpointRouteBuilder MapContentCommandEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapCreatePageEndpoint().MapUpdatePageEndpoint().MapChangePageStatusEndpoints().MapStoryAdminEndpoints();
    internal static IEndpointRouteBuilder MapContentQueryEndpoints(this IEndpointRouteBuilder endpoints) => endpoints.MapGetPageEndpoint().MapGetArticlesEndpoint().MapListPagesEndpoint().MapGetPlacementEndpoint().MapGetStoriesEndpoints();
}
