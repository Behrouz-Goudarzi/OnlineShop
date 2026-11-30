using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Audit.Features.AuditEntries;
using OnlineShop.Services.Pos.Domain;
using OnlineShop.Services.Pos.Features.Shifts;
using OnlineShop.Services.Pos.Persistence;

namespace OnlineShop.Services.Pos.Features.Sales.Void;

internal sealed record VoidPosSaleRequest(string Reason);

internal static class VoidPosSale
{
    public static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/sales/{saleId:guid}/void", HandleAsync).WithName("VoidPosSale");

    private static async Task<IResult> HandleAsync(Guid saleId, VoidPosSaleRequest request, ClaimsPrincipal principal,
        HttpContext http, PosDbContext db, IAuditWriter audit, CancellationToken cancellationToken)
    {
        var supervisorId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(supervisorId)) return Results.Unauthorized();
        if (request.Reason is null || request.Reason.Trim().Length is < 3 or > 500)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["reason"] = ["دلیل ابطال باید بین ۳ تا ۵۰۰ نویسه باشد."] });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await AcquireSaleLockAsync(db, saleId, cancellationToken);
        var sale = await db.PosSales.Include(x => x.Payments)
            .SingleOrDefaultAsync(x => x.Id == saleId, cancellationToken);
        if (sale is null) return Results.NotFound();
        if (sale.VoidedAt is not null)
        {
            if (sale.VoidedBy == supervisorId && sale.VoidReason == request.Reason.Trim())
            {
                await transaction.CommitAsync(cancellationToken);
                return Results.Ok(ToResponse(sale));
            }
            return Results.Conflict(new { message = "این فروش قبلاً با دلیل دیگری باطل شده است." });
        }

        await PosShiftLock.AcquireAsync(db, sale.ShiftId, cancellationToken);
        var shift = await db.CashierShifts.SingleOrDefaultAsync(x => x.Id == sale.ShiftId
            && x.ClosedAt == null, cancellationToken);
        if (shift is null) return Results.Conflict(new { message = "ابطال فقط در شیفت باز همان فروش امکان‌پذیر است." });

        try
        {
            sale.Void(supervisorId, request.Reason, DateTimeOffset.UtcNow);
            shift.RegisterCashRefund(sale.Total);
        }
        catch (InvalidOperationException exception)
        {
            return Results.Conflict(new { message = exception.Message });
        }
        catch (ArgumentException exception)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["sale"] = [exception.Message] });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        await audit.RecordAsync(
            action: $"POST /api/pos/sales/{saleId}/void",
            entityType: "PosSale",
            entityId: saleId.ToString("D"),
            actorId: supervisorId,
            actorName: principal.Identity?.Name,
            before: JsonSerializer.Serialize(new { sale.Id, sale.Total, VoidedAt = (DateTimeOffset?)null }),
            after: JsonSerializer.Serialize(new { sale.Id, sale.Total, sale.VoidedAt, sale.VoidReason }),
            ipAddress: http.Connection.RemoteIpAddress?.ToString(),
            cancellationToken: cancellationToken);
        return Results.Ok(ToResponse(sale));
    }

    private static object ToResponse(PosSale sale) => new { sale.Id, sale.ReceiptNumber, sale.Total, sale.VoidedAt, sale.VoidedBy, sale.VoidReason };

    private static Task<int> AcquireSaleLockAsync(PosDbContext db, Guid saleId, CancellationToken cancellationToken)
    {
        var resource = $"pos.sale.void.{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(saleId.ToString("N"))))}";
        return db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not acquire the POS void lock.', 1;
            """, cancellationToken);
    }
}
