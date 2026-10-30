using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Services.Cart.Features.Cart;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.AddCartItem;

internal static class AddCartItemEndpoint
{
    internal static IEndpointRouteBuilder MapAddCartItemEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPost("/api/cart/items", HandleAsync).AllowAnonymous(); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, CartItemRequest body, ICartDbContext db, IProductSnapshotReader products, Currency currency, CancellationToken ct)
    {
        if (!Guid.TryParse(body.ProductId, out var productId) || body.Quantity < 1) return Results.BadRequest();
        var snapshot = await products.GetAsync(productId, ct) ?? throw new KeyNotFoundException("Product not found.");
        var cart = await CartEndpointSupport.LoadAsync(request, db, currency, ct); cart.Add(snapshot, body.Quantity); return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
