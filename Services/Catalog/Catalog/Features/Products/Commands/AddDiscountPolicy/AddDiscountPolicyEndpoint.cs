using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddDiscountPolicy;

internal static class AddDiscountPolicyEndpoint
{
    internal static IEndpointRouteBuilder MapAddDiscountPolicyEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/discount-policies", AddDiscountPolicyHandler.HandleAsync)
            .WithName("AddCatalogDiscountPolicy")
            .AddEndpointFilter<ValidationEndpointFilter<AddDiscountPolicyRequest>>();
        return endpoints;
    }
}
