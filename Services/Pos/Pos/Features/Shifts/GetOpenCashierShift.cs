using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Shifts;

internal static class GetOpenCashierShift
{
    public static void Map(IEndpointRouteBuilder endpoints) => endpoints.MapGet("/shifts/open", HandleAsync).WithName("GetOpenCashierShift");

    private static async Task<IResult> HandleAsync(Guid terminalId, HttpContext http, PosDbContext db, CancellationToken cancellationToken)
    {
        var cashierId = http.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        var shift = await db.CashierShifts.AsNoTracking()
            .Where(x => x.TerminalId == terminalId && x.CashierId == cashierId && x.ClosedAt == null)
            .Select(x => new { x.Id, x.TerminalId, x.OpeningCash, x.ExpectedCash, x.OpenedAt })
            .SingleOrDefaultAsync(cancellationToken);
        return Results.Ok(shift);
    }
}
