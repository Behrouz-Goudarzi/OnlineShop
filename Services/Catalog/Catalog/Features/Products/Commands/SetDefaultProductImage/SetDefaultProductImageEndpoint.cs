using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.SetDefaultProductImage;

internal static class SetDefaultProductImageEndpoint
{
    internal static IEndpointRouteBuilder MapSetDefaultProductImageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/images/{imageId:guid}/default", SetDefaultProductImageHandler.HandleAsync)
            .WithName("SetCatalogProductDefaultImage");
        return endpoints;
    }
}
