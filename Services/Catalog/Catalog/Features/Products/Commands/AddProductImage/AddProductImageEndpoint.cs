using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddProductImage;

internal static class AddProductImageEndpoint
{
    internal static IEndpointRouteBuilder MapAddProductImageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/images", AddProductImageHandler.HandleAsync)
            .WithName("AddCatalogProductImage")
            .AddEndpointFilter<ValidationEndpointFilter<AddProductImageRequest>>();
        return endpoints;
    }
}
