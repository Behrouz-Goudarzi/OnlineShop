using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Queries.GetProducts;

internal static class GetProductsEndpoint
{
    internal static IEndpointRouteBuilder MapGetProductsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/catalog/products", GetProductsHandler.HandleAsync)
            .WithName("GetCatalogProducts")
            .AllowAnonymous()
            .AddEndpointFilter<ValidationEndpointFilter<GetProductsRequest>>();
        return endpoints;
    }
}
