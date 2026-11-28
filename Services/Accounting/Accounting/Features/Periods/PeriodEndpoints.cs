using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Accounting.Domain.Periods;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Accounting.Features.Invoices;
using OnlineShop.Services.Accounting.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Accounting.Features.Periods;

internal sealed record FiscalPeriodRow(Guid Id, int Year, DateOnly Start, DateOnly End, bool IsClosed, DateTimeOffset? ClosedAt);

internal sealed record CreatePeriodRequest(int Year);

/// <summary>
/// §7 fiscal periods. Closing is refused while a payment is still waiting for its gateway answer,
/// so a closing can never leave an unposted sale behind (D-18).
/// </summary>
internal static class PeriodEndpoints
{
    internal static IEndpointRouteBuilder MapPeriodEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var admin = endpoints.MapGroup("/api/accounting/periods").RequireAuthorization("BackOffice");
        admin.MapGet("", ListAsync).WithName("ListFiscalPeriods");
        admin.MapPost("", CreateAsync).WithName("CreateFiscalPeriod");
        admin.MapPost("/{periodId:guid}/close", CloseAsync).WithName("CloseFiscalPeriod");
        admin.MapPost("/{periodId:guid}/reopen", ReopenAsync).WithName("ReopenFiscalPeriod");
        return endpoints;
    }

    private static async Task<IResult> ListAsync(AccountingDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Set<FiscalPeriod>().OrderByDescending(period => period.Year)
            .Select(period => new FiscalPeriodRow(period.Id.Value, period.Year, period.Start, period.End,
                period.IsClosed, period.ClosedAt))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> CreateAsync(CreatePeriodRequest request, AccountingDbContext db,
        CancellationToken cancellationToken)
    {
        if (request.Year is < 1300 or > 1600)
            return Results.Problem("سال مالی معتبر نیست.", statusCode: StatusCodes.Status400BadRequest,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.RequestInvalid });
        if (await db.Set<FiscalPeriod>().AnyAsync(period => period.Year == request.Year, cancellationToken))
            return Results.Conflict(new { code = ErrorCodes.RequestInvalid, message = "این سال مالی قبلاً ساخته شده است." });

        var (_, start, end) = SalesInvoiceService.FiscalYearOf(DateTimeOffset.UtcNow);
        var calendar = new System.Globalization.PersianCalendar();
        start = DateOnly.FromDateTime(calendar.ToDateTime(request.Year, 1, 1, 0, 0, 0, 0));
        end = DateOnly.FromDateTime(calendar.ToDateTime(request.Year, 12, calendar.GetDaysInMonth(request.Year, 12), 23, 59, 59, 0));

        var period = FiscalPeriod.Create(request.Year, start, end);
        db.Set<FiscalPeriod>().Add(period);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/accounting/periods/{period.Id.Value}",
            new FiscalPeriodRow(period.Id.Value, period.Year, period.Start, period.End, period.IsClosed, period.ClosedAt));
    }

    private static async Task<IResult> CloseAsync(Guid periodId, AccountingDbContext db,
        IPendingPaymentReader pendingPayments, CancellationToken cancellationToken)
    {
        var period = await db.Set<FiscalPeriod>()
            .FirstOrDefaultAsync(item => item.Id == FiscalPeriodId.From(periodId), cancellationToken);
        if (period is null) return Results.NotFound();

        var pending = await pendingPayments.CountPendingAsync(DateTimeOffset.UtcNow, cancellationToken);
        if (pending > 0)
            return Results.Problem(title: "بستن دوره ممکن نیست",
                detail: $"{pending} پرداخت هنوز در انتظار پاسخ درگاه است؛ ابتدا آن‌ها را تعیین تکلیف کنید.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = ErrorCodes.AccountingPeriodClosed, ["pending"] = pending });

        period.Close(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new FiscalPeriodRow(period.Id.Value, period.Year, period.Start, period.End, period.IsClosed, period.ClosedAt));
    }

    private static async Task<IResult> ReopenAsync(Guid periodId, AccountingDbContext db, CancellationToken cancellationToken)
    {
        var period = await db.Set<FiscalPeriod>()
            .FirstOrDefaultAsync(item => item.Id == FiscalPeriodId.From(periodId), cancellationToken);
        if (period is null) return Results.NotFound();
        period.Reopen();
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new FiscalPeriodRow(period.Id.Value, period.Year, period.Start, period.End, period.IsClosed, period.ClosedAt));
    }
}
