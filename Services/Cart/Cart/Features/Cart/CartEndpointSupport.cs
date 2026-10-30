using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;
using ShoppingCart = OnlineShop.Services.Cart.Domain.Carts.Cart;

namespace OnlineShop.Services.Cart.Features.Cart;

internal static class CartEndpointSupport
{
    internal static CartId GetCartId(HttpRequest request) => Guid.TryParse(request.Headers["X-Cart-Id"].FirstOrDefault(), out var id) && id != Guid.Empty ? CartId.From(id) : throw new BadHttpRequestException("X-Cart-Id header is required.");
    internal static async Task<ShoppingCart> LoadAsync(HttpRequest request, ICartDbContext db, Currency currency, CancellationToken ct)
    {
        var id = GetCartId(request); var cart = await db.Set<ShoppingCart>().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        if (cart is not null) return cart;
        cart = ShoppingCart.Create(id, currency); db.Set<ShoppingCart>().Add(cart); return cart;
    }
    internal static async Task<IResult> SaveAsync(ShoppingCart cart, ICartDbContext db, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); return Results.Ok(CartMapper.Map(cart)); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { message = "سبد همزمان تغییر کرده است؛ دوباره تلاش کنید." }); }
    }
}
