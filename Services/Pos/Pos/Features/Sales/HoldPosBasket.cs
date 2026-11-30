using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Features.Shifts;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Sales;

internal sealed record HoldPosBasketLineRequest(Guid ProductId, string Name, string? Sku, string Barcode,
    string SalesUnit, decimal PricePerUnit, decimal MinimumQuantity, decimal OrderIncrement, decimal Quantity);
internal sealed record HoldPosBasketRequest(Guid ShiftId, IReadOnlyList<HoldPosBasketLineRequest> Lines);

internal static class HoldPosBasket
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/baskets/hold", HandleAsync).WithName("HoldPosBasket");

    private static async Task<IResult> HandleAsync(HoldPosBasketRequest request, ClaimsPrincipal principal,
        PosDbContext db, CancellationToken cancellationToken)
    {
        var cashierId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        if (request.ShiftId == Guid.Empty || request.Lines is not { Count: > 0 and <= 100 }
            || request.Lines.Any(line => line.ProductId == Guid.Empty || string.IsNullOrWhiteSpace(line.Name)
                || line.PricePerUnit <= 0 || line.MinimumQuantity <= 0 || line.OrderIncrement <= 0 || line.Quantity < line.MinimumQuantity
                || line.Name.Length > 200 || (line.Sku?.Length ?? 0) > 64 || line.Barcode is null || line.Barcode.Length > 80
                || line.SalesUnit is null || line.SalesUnit.Length > 32))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["basket"] = ["سبد نگه‌داشته‌شده معتبر نیست."] });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await PosShiftLock.AcquireAsync(db, request.ShiftId, cancellationToken);
        var shift = await db.CashierShifts.SingleOrDefaultAsync(x => x.Id == request.ShiftId
            && x.CashierId == cashierId && x.ClosedAt == null, cancellationToken);
        if (shift is null) return Results.Conflict(new { message = "شیفت فعال متعلق به این صندوقدار پیدا نشد." });

        var lines = request.Lines.Select(line => PosHeldBasketLine.Create(line.ProductId, line.Name, line.Sku,
            line.Barcode, line.SalesUnit, line.PricePerUnit, line.MinimumQuantity, line.OrderIncrement, line.Quantity)).ToArray();
        var basket = PosHeldBasket.Hold(shift.Id, shift.TerminalId, cashierId, DateTimeOffset.UtcNow, lines);
        db.HeldBaskets.Add(basket);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created($"/api/pos/baskets/{basket.Id}", new { basket.Id, basket.HeldAt, LineCount = basket.Lines.Count });
    }
}
