using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductDetails;

internal static class UpdateProductDetailsEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateProductDetailsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}", UpdateProductDetailsHandler.HandleAsync)
            .WithName("UpdateCatalogProductDetails")
            .AddEndpointFilter<ValidationEndpointFilter<UpdateProductDetailsRequest>>();
        return endpoints;
    }
}
