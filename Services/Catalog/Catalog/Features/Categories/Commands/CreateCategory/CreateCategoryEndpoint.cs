using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Categories.Commands.CreateCategory;

internal static class CreateCategoryEndpoint
{
    internal static IEndpointRouteBuilder MapCreateCategoryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/categories", CreateCategoryHandler.HandleAsync).WithName("CreateCatalogCategory");
        return endpoints;
    }
}
