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
    private static async Task<IResult> HandleAsync(HttpRequest request, Guid productId, QuantityRequest body, ICartDbContext db, OnlineShop.Shared.Contracts.IProductSnapshotReader products, CancellationToken ct)
    {
        var cart = await CartEndpointSupport.LoadAsync(request, db, ct); var typed = CatalogProductId.From(productId);
        if (body.Quantity < 1) { var removed = cart.Remove(typed); if (removed is not null) db.Set<CartLine>().Remove(removed); }
        else
        {
            var product = await products.GetAsync(productId, ct) ?? throw new KeyNotFoundException("Product not found.");
            var discount = (product.DiscountTiers ?? []).OrderByDescending(x => x.MinimumQuantity).FirstOrDefault(x => body.Quantity >= x.MinimumQuantity)?.Percentage ?? 0;
            cart.Set(typed, body.Quantity, discount);
        }
        return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
