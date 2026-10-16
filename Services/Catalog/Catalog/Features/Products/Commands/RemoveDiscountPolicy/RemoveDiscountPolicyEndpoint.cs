using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.RemoveDiscountPolicy;

internal static class RemoveDiscountPolicyEndpoint
{
    internal static IEndpointRouteBuilder MapRemoveDiscountPolicyEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapDelete("/api/catalog/products/{productId:guid}/discount-policies/{policyId:guid}", RemoveDiscountPolicyHandler.HandleAsync)
            .WithName("RemoveCatalogDiscountPolicy");
        return endpoints;
    }
}
