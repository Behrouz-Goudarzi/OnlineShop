using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Categories.Commands.UpdateCategory;

internal static class UpdateCategoryEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateCategoryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/categories/{categoryId:guid}", UpdateCategoryHandler.HandleAsync).WithName("UpdateCatalogCategory");
        return endpoints;
    }
}
