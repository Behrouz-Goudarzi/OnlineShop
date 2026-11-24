using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductCategory;

internal static class ChangeProductCategoryEndpoint
{
    internal static IEndpointRouteBuilder MapChangeProductCategoryEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/category", ChangeProductCategoryHandler.HandleAsync)
            .WithName("ChangeCatalogProductCategory")
            .AddEndpointFilter<ValidationEndpointFilter<ChangeProductCategoryRequest>>();
        return endpoints;
    }
}
