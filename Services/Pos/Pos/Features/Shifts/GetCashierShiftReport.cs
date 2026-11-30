using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Shifts;

internal static class GetCashierShiftReport
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/shifts/{shiftId:guid}/report", HandleAsync).WithName("GetCashierShiftReport");

    private static async Task<IResult> HandleAsync(Guid shiftId, ClaimsPrincipal principal, PosDbContext db,
        CancellationToken cancellationToken)
    {
        var cashierId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();

        var shift = await db.CashierShifts.AsNoTracking()
            .Where(x => x.Id == shiftId && x.CashierId == cashierId)
            .Select(x => new { x.Id, x.TerminalId, x.CashierId, x.OpeningCash, x.ExpectedCash, x.ClosingCash, x.CashDifference, x.OpenedAt, x.ClosedAt })
            .SingleOrDefaultAsync(cancellationToken);
        if (shift is null) return Results.NotFound();

        var sales = await db.PosSales.AsNoTracking().Where(x => x.ShiftId == shiftId)
            .Select(x => new { x.Id, x.ReceiptNumber, x.Total, x.VoidedAt, Payments = x.Payments.Select(payment => new { payment.Method, payment.Amount }).ToList() })
            .ToListAsync(cancellationToken);
        var activeSales = sales.Where(sale => sale.VoidedAt is null).ToArray();
        var payments = activeSales.SelectMany(sale => sale.Payments)
            .GroupBy(payment => payment.Method)
            .Select(group => new { Method = group.Key.ToString(), Total = group.Sum(payment => payment.Amount), Count = group.Count() })
            .OrderBy(payment => payment.Method)
            .ToArray();

        return Results.Ok(new
        {
            Kind = shift.ClosedAt is null ? "X" : "Z",
            shift.Id,
            shift.TerminalId,
            shift.CashierId,
            shift.OpeningCash,
            shift.ExpectedCash,
            shift.ClosingCash,
            shift.CashDifference,
            shift.OpenedAt,
            shift.ClosedAt,
            SaleCount = activeSales.Length,
            SalesTotal = activeSales.Sum(sale => sale.Total),
            VoidedSaleCount = sales.Count - activeSales.Length,
            CashRefundTotal = sales.Where(sale => sale.VoidedAt is not null).Sum(sale => sale.Total),
            LatestReceiptNumber = sales.Select(sale => (long?)sale.ReceiptNumber).Max(),
            Payments = payments
        });
    }
}
