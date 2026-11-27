using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Features.Cart;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.SetCartItemQuantity;

internal static class SetCartItemQuantityEndpoint
{
    internal static IEndpointRouteBuilder MapSetCartItemQuantityEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPut("/api/cart/items/{productId:guid}", HandleAsync).AllowAnonymous().RequireRateLimiting("public-write"); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, Guid productId, QuantityRequest body, ICartDbContext db, OnlineShop.Shared.Contracts.IProductSnapshotReader products, Currency currency, CancellationToken ct)
    {
        var cart = await CartEndpointSupport.LoadAsync(request, db, currency, ct); var typed = CatalogProductId.From(productId);
        if (body.Quantity < 1) { var removed = cart.Remove(typed); if (removed is not null) db.Set<CartLine>().Remove(removed); }
        else
        {
            var product = await products.GetAsync(productId, ct) ?? throw new KeyNotFoundException("Product not found.");
            try { cart.Set(product, body.Quantity); }
            catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
            {
                return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }
        return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
