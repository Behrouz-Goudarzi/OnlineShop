using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;

internal static class AddBundleItemEndpoint
{
    internal static IEndpointRouteBuilder MapAddBundleItemEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/catalog/products/{productId:guid}/bundle-items", AddBundleItemHandler.HandleAsync)
            .WithName("AddCatalogBundleItem")
            .AddEndpointFilter<ValidationEndpointFilter<AddBundleItemRequest>>();
        return endpoints;
    }
}
