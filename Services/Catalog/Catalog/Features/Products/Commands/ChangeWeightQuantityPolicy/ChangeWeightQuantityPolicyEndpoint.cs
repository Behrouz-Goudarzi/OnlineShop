using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.ChangeWeightQuantityPolicy;

internal static class ChangeWeightQuantityPolicyEndpoint
{
    internal static IEndpointRouteBuilder MapChangeWeightQuantityPolicyEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/weight-quantity-policy", ChangeWeightQuantityPolicyHandler.HandleAsync)
            .WithName("ChangeCatalogWeightQuantityPolicy")
            .AddEndpointFilter<ValidationEndpointFilter<ChangeWeightQuantityPolicyRequest>>();
        return endpoints;
    }
}
