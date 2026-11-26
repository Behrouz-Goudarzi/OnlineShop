using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.UpdateProductAdmin;

internal static class UpdateProductAdminEndpoint
{
    internal static IEndpointRouteBuilder MapUpdateProductAdminEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/catalog/products/{productId:guid}/admin", UpdateProductAdminHandler.HandleAsync)
            .WithName("UpdateCatalogProductAdmin")
            .AddEndpointFilter<ValidationEndpointFilter<UpdateProductAdminRequest>>();
        return endpoints;
    }
}
