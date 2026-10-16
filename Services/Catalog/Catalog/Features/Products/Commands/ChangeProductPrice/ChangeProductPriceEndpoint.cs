using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeProductPrice;

internal static class ChangeProductPriceEndpoint
{
    internal static IEndpointRouteBuilder MapChangeProductPriceEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPatch("/api/catalog/products/{productId:guid}/price", ChangeProductPriceHandler.HandleAsync)
            .WithName("ChangeCatalogProductPrice")
            .AddEndpointFilter<ValidationEndpointFilter<ChangeProductPriceRequest>>();
        return endpoints;
    }
}
