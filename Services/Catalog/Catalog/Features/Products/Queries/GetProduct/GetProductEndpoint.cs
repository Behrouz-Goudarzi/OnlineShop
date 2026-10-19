using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProduct;

internal static class GetProductEndpoint
{
    internal static IEndpointRouteBuilder MapGetProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog/products/{productId:guid}", GetProductHandler.HandlePublicAsync)
            .WithName("GetCatalogProduct").AllowAnonymous();
        endpoints.MapGet("/api/admin/catalog/products/{productId:guid}", GetProductHandler.HandleAsync)
            .WithName("GetAdminCatalogProduct").RequireAuthorization("BackOffice");
        return endpoints;
    }
}
