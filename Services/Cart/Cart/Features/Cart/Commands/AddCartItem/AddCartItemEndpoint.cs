using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;
using OnlineShop.Services.Cart.Domain.Carts.Entities;
using OnlineShop.Services.Cart.Features.Cart;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Cart.Features.Cart.Commands.AddCartItem;

internal static class AddCartItemEndpoint
{
    internal static IEndpointRouteBuilder MapAddCartItemEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPost("/api/cart/items", HandleAsync).AllowAnonymous().RequireRateLimiting("public-write"); return endpoints; }
    private static async Task<IResult> HandleAsync(HttpRequest request, CartItemRequest body, ICartDbContext db, IProductSnapshotReader products, Currency currency, CancellationToken ct)
    {
        if (!Guid.TryParse(request.Headers["Idempotency-Key"].FirstOrDefault(), out var operationId) || operationId == Guid.Empty)
            return Results.Problem("هدر Idempotency-Key معتبر الزامی است.", statusCode: StatusCodes.Status400BadRequest);
        if (!Guid.TryParse(body.ProductId, out var productId) || body.Quantity < 1)
            return Results.Problem("شناسه محصول یا مقدار درخواستی معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);
        var cartId = CartEndpointSupport.GetCartId(request);
        var typedProductId = CatalogProductId.From(productId);
        var priorOperation = await db.Set<CartAddOperation>().SingleOrDefaultAsync(operation => operation.Id == operationId && operation.CartId == cartId, ct);
        if (priorOperation is not null && (priorOperation.ProductId != typedProductId || priorOperation.Quantity != body.Quantity))
            return Results.Conflict(new { code = "idempotency.key_reused", message = "کلید Idempotency-Key برای درخواست متفاوتی استفاده شده است." });

        var cart = await CartEndpointSupport.LoadAsync(request, db, currency, ct);
        if (priorOperation is not null) return Results.Ok(CartMapper.Map(cart));
        var snapshot = await products.GetAsync(productId, ct) ?? throw new KeyNotFoundException("Product not found.");
        try { cart.Add(snapshot, body.Quantity); }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
        {
            return Results.Problem(ex.Message, statusCode: StatusCodes.Status400BadRequest);
        }
        db.Set<CartAddOperation>().Add(CartAddOperation.Create(operationId, cartId, typedProductId, body.Quantity));
        return await CartEndpointSupport.SaveAsync(cart, db, ct);
    }
}
