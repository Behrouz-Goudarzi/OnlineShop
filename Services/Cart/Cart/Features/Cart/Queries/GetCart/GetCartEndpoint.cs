using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Cart.Features.Cart;
using OnlineShop.Shared.Seedwork.ValueObjects;
using ShoppingCart = OnlineShop.Services.Cart.Domain.Carts.Cart;

namespace OnlineShop.Services.Cart.Features.Cart.Queries.GetCart;

internal static class GetCartEndpoint
{
    internal static IEndpointRouteBuilder MapGetCartEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapGet("/api/cart", HandleAsync).AllowAnonymous(); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, ICartDbContext db, Currency currency, CancellationToken ct)
    {
        var id = CartEndpointSupport.GetCartId(request); var cart = await db.Set<ShoppingCart>().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct);
        return Results.Ok(CartMapper.Map(cart ?? ShoppingCart.Create(id, currency)));
    }
}
