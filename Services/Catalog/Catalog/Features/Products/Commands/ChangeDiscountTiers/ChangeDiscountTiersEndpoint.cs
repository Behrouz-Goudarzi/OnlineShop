using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeDiscountTiers;

internal static class ChangeDiscountTiersEndpoint
{
    internal static IEndpointRouteBuilder MapChangeDiscountTiersEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/quantity-discounts", ChangeDiscountTiersHandler.HandleAsync)
            .WithName("ChangeCatalogQuantityDiscounts")
            .AddEndpointFilter<ValidationEndpointFilter<ChangeDiscountTiersRequest>>();
        return endpoints;
    }
}
