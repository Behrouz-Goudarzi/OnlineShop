using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Sales;

internal static class ResumePosBasket
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/baskets/{basketId:guid}/resume", HandleAsync).WithName("ResumePosBasket");

    private static async Task<IResult> HandleAsync(Guid basketId, ClaimsPrincipal principal, PosDbContext db,
        CancellationToken cancellationToken)
    {
        var cashierId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        var basket = await db.HeldBaskets.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == basketId && x.CashierId == cashierId, cancellationToken);
        if (basket is null) return Results.NotFound();
        if (!basket.IsHeld) return Results.Conflict(new { message = "این سبد قبلاً بازیابی شده است." });
        var shiftIsOpen = await db.CashierShifts.AnyAsync(x => x.Id == basket.ShiftId
            && x.CashierId == cashierId && x.ClosedAt == null, cancellationToken);
        if (!shiftIsOpen) return Results.Conflict(new { message = "شیفت مربوط به این سبد بسته شده است." });

        try { basket.Resume(DateTimeOffset.UtcNow); }
        catch (InvalidOperationException) { return Results.Conflict(new { message = "این سبد قبلاً بازیابی شده است." }); }
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(new { message = "این سبد هم‌زمان در صندوق دیگری بازیابی شد." }); }
        return Results.Ok(new
        {
            basket.Id,
            Lines = basket.Lines.Select(line => new { line.ProductId, line.Name, line.Sku, line.Barcode,
                line.SalesUnit, line.PricePerUnit, line.MinimumQuantity, line.OrderIncrement, line.Quantity })
        });
    }
}
