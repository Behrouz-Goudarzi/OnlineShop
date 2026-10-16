using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ArchiveProduct;

internal static class ArchiveProductEndpoint
{
    internal static IEndpointRouteBuilder MapArchiveProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/archive", ArchiveProductHandler.HandleAsync)
            .WithName("ArchiveCatalogProduct");
        return endpoints;
    }
}
