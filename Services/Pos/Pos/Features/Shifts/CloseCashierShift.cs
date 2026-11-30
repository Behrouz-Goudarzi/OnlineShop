using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Shifts;

internal static class CloseCashierShift
{
    internal sealed record Request(decimal CountedCash);

    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/shifts/{shiftId:guid}/close", HandleAsync).WithName("CloseCashierShift");

    private static async Task<IResult> HandleAsync(Guid shiftId, Request request, HttpContext http, PosDbContext db, CancellationToken cancellationToken)
    {
        var cashierId = http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(cashierId)) return Results.Unauthorized();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await PosShiftLock.AcquireAsync(db, shiftId, cancellationToken);
        var shift = await db.CashierShifts.SingleOrDefaultAsync(x => x.Id == shiftId && x.CashierId == cashierId, cancellationToken);
        if (shift is null) return Results.NotFound();
        if (await db.HeldBaskets.AnyAsync(x => x.ShiftId == shiftId && x.ResumedAt == null, cancellationToken))
            return Results.Conflict(new { message = "ابتدا سبدهای نگه‌داشته‌شده را بازیابی و تعیین تکلیف کنید." });
        if (request.CountedCash < 0) return Results.ValidationProblem(new Dictionary<string, string[]> { ["cash"] = ["مبلغ نمی‌تواند منفی باشد."] });
        try { shift.Close(request.CountedCash, shift.ExpectedCash, DateTimeOffset.UtcNow); }
        catch (InvalidOperationException) { return Results.Conflict(new { message = "این شیفت قبلاً بسته شده است." }); }
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new { shift.Id, shift.ClosingCash, shift.CashDifference, shift.ClosedAt });
    }
}
