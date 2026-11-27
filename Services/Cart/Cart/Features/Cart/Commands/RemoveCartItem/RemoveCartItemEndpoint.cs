using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Features.Cart;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.RemoveCartItem;

internal static class RemoveCartItemEndpoint
{
    internal static IEndpointRouteBuilder MapRemoveCartItemEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapDelete("/api/cart/items/{productId:guid}", HandleAsync).AllowAnonymous().RequireRateLimiting("public-write"); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, Guid productId, ICartDbContext db, Currency currency, CancellationToken ct)
    {
        var cart = await CartEndpointSupport.LoadAsync(request, db, currency, ct); var removed = cart.Remove(CatalogProductId.From(productId)); if (removed is not null) db.Set<CartLine>().Remove(removed); return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
