using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Categories.Queries.GetCategories;

internal static class GetCategoriesEndpoint
{
    internal static IEndpointRouteBuilder MapGetCategoriesEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog/categories", GetCategoriesHandler.HandlePublicAsync).WithName("GetCatalogCategories").AllowAnonymous();
        endpoints.MapGet("/api/admin/catalog/categories", GetCategoriesHandler.HandleAdminAsync).WithName("GetAdminCatalogCategories").RequireAuthorization("BackOffice");
        return endpoints;
    }
}
