using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Sales;

internal static class ListHeldPosBaskets
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/shifts/{shiftId:guid}/held-baskets", HandleAsync).WithName("ListHeldPosBaskets");

    private static async Task<IResult> HandleAsync(Guid shiftId, ClaimsPrincipal principal, PosDbContext db,
        CancellationToken cancellationToken)
    {
        var cashierId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        var canRead = await db.CashierShifts.AnyAsync(x => x.Id == shiftId && x.CashierId == cashierId && x.ClosedAt == null, cancellationToken);
        if (!canRead) return Results.NotFound();
        var baskets = await db.HeldBaskets.AsNoTracking().Where(x => x.ShiftId == shiftId && x.CashierId == cashierId && x.ResumedAt == null)
            .OrderBy(x => x.HeldAt)
            .Select(x => new { x.Id, x.HeldAt, LineCount = x.Lines.Count, Preview = x.Lines.Select(line => line.Name).FirstOrDefault() })
            .ToListAsync(cancellationToken);
        return Results.Ok(baskets);
    }
}
