using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.RemoveProductImage;

internal static class RemoveProductImageEndpoint
{
    internal static IEndpointRouteBuilder MapRemoveProductImageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/images/{imageId:guid}", RemoveProductImageHandler.HandleAsync)
            .WithName("RemoveCatalogProductImage");
        return endpoints;
    }
}
