using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Features.Cart;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.SetCartItemQuantity;

internal static class SetCartItemQuantityEndpoint
{
    internal static IEndpointRouteBuilder MapSetCartItemQuantityEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPut("/api/cart/items/{productId:guid}", HandleAsync).AllowAnonymous(); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, Guid productId, QuantityRequest body, ICartDbContext db, CancellationToken ct)
    {
        var cart = await CartEndpointSupport.LoadAsync(request, db, ct); var typed = CatalogProductId.From(productId);
        if (body.Quantity < 1) { var removed = cart.Remove(typed); if (removed is not null) db.Set<CartLine>().Remove(removed); }
        else cart.Set(typed, body.Quantity);
        return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
