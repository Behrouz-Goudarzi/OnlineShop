using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.CreateProduct;

internal static class CreateProductEndpoint
{
    internal static IEndpointRouteBuilder MapCreateProductEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products", CreateProductHandler.HandleAsync)
            .WithName("CreateCatalogProduct")
            .AddEndpointFilter<ValidationEndpointFilter<CreateProductRequest>>();
        return endpoints;
    }
}
