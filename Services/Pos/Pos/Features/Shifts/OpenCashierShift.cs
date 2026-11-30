using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Shifts;

internal static class OpenCashierShift
{
    internal sealed record Request(Guid TerminalId, decimal OpeningCash);

    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/shifts", HandleAsync).WithName("OpenCashierShift");

    private static async Task<IResult> HandleAsync(Request request, HttpContext http, PosDbContext db, CancellationToken cancellationToken)
    {
        if (request.TerminalId == Guid.Empty || request.OpeningCash < 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["shift"] = ["صندوق و موجودی اولیه معتبر الزامی است."] });
        var cashierId = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        var terminalExists = await db.Terminals.AnyAsync(x => x.Id == request.TerminalId && x.IsActive, cancellationToken);
        if (!terminalExists) return Results.ValidationProblem(new Dictionary<string, string[]> { ["terminalId"] = ["صندوق فعال پیدا نشد."] });
        var exists = await db.CashierShifts.AnyAsync(x => x.TerminalId == request.TerminalId && x.CashierId == cashierId && x.ClosedAt == null, cancellationToken);
        if (exists) return Results.Conflict(new { message = "برای این صندوق شیفت بازی دارید." });
        var shift = CashierShift.Open(request.TerminalId, cashierId, request.OpeningCash, DateTimeOffset.UtcNow);
        db.Add(shift);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException) { return Results.Conflict(new { message = "یک شیفت فعال از قبل برای این صندوق ثبت شده است." }); }
        return Results.Created($"/api/pos/shifts/{shift.Id}", new { shift.Id, shift.TerminalId, shift.OpeningCash, shift.OpenedAt });
    }
}
