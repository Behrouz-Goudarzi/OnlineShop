using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.PublishProduct;

internal static class PublishProductEndpoint
{
    internal static IEndpointRouteBuilder MapPublishProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/publish", PublishProductHandler.HandleAsync)
            .WithName("PublishCatalogProduct");
        return endpoints;
    }
}
