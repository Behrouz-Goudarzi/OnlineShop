using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Loyalty.Domain.AbandonedCarts;
using OnlineShop.Services.Loyalty.Domain.AbandonedCarts.Enumerations;
using OnlineShop.Services.Loyalty.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Loyalty.Features.AbandonedCarts;

internal sealed record CartActivityRequest(string CartId, decimal Value, int LineCount);

internal sealed record AbandonedCartRow(Guid Id, string CartId, Guid? UserId, decimal Value, int LineCount,
    string Status, int ReminderCount, DateTimeOffset LastActivityAt, Guid? ConvertedOrderId);

internal sealed record AbandonedCartReport(int Open, int Reminded, int Converted, int Closed, decimal OpenValue,
    decimal ConvertedValue, decimal ConversionRate);

/// <summary>
/// D-40: the storefront reports cart activity, the worker decides when a cart is abandoned, and the
/// back office sees the recovery report. A conversion is measured from a real order, never guessed.
/// </summary>
internal static class AbandonedCartEndpoints
{
    internal static IEndpointRouteBuilder MapAbandonedCartEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/abandoned-carts/activity", ReportAsync).AllowAnonymous()
            .WithName("ReportCartActivity");

        var admin = endpoints.MapGroup("/api/admin/abandoned-carts").RequireAuthorization("BackOffice");
        admin.MapGet("", ListAsync).WithName("ListAbandonedCarts");
        admin.MapGet("/report", ReportSummaryAsync).WithName("AbandonedCartReport");
        admin.MapPost("/{id:guid}/remind", RemindAsync).WithName("RemindAbandonedCart");
        return endpoints;
    }

    private static async Task<IResult> ReportAsync(CartActivityRequest request, ClaimsPrincipal principal,
        LoyaltyDbContext db, INotificationSink notifications, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.CartId))
            return Results.Problem("شناسهٔ سبد الزامی است.", statusCode: StatusCodes.Status400BadRequest);
        var userId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed)
            ? parsed
            : (Guid?)null;
        var now = DateTimeOffset.UtcNow;
        var cart = await db.Set<AbandonedCart>()
            .FirstOrDefaultAsync(row => row.CartId == request.CartId, cancellationToken);
        if (cart is null)
        {
            db.Set<AbandonedCart>().Add(AbandonedCart.Capture(request.CartId, userId, request.Value,
                request.LineCount, now));
        }
        else
        {
            cart.Touch(request.Value, request.LineCount, now);
        }
        await db.SaveChangesAsync(cancellationToken);
        _ = notifications;
        return Results.Ok(new { recorded = true });
    }

    private static async Task<IResult> ListAsync(LoyaltyDbContext db, string? status, int? skip, int? take,
        CancellationToken cancellationToken)
    {
        var query = db.Set<AbandonedCart>().AsNoTracking();
        if (Enum.TryParse<AbandonedCartStatus>(status, true, out var parsed))
            query = query.Where(row => row.Status == parsed);
        var rows = await query.OrderByDescending(row => row.LastActivityAt)
            .Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(take ?? 50, 1, 200))
            .Select(row => new AbandonedCartRow(row.Id, row.CartId, row.UserId, row.Value, row.LineCount,
                row.Status.ToString(), row.ReminderCount, row.LastActivityAt, row.ConvertedOrderId))
            .ToListAsync(cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> ReportSummaryAsync(LoyaltyDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Set<AbandonedCart>().AsNoTracking()
            .Select(row => new { row.Status, row.Value })
            .ToListAsync(cancellationToken);
        var open = rows.Where(row => row.Status == AbandonedCartStatus.Open).ToList();
        var reminded = rows.Count(row => row.Status == AbandonedCartStatus.Reminded);
        var converted = rows.Where(row => row.Status == AbandonedCartStatus.Converted).ToList();
        var closed = rows.Count(row => row.Status == AbandonedCartStatus.Closed);
        var total = rows.Count;
        return Results.Ok(new AbandonedCartReport(open.Count, reminded, converted.Count, closed,
            open.Sum(row => row.Value), converted.Sum(row => row.Value),
            total == 0 ? 0 : Math.Round((decimal)converted.Count / total * 100, 1)));
    }

    private static async Task<IResult> RemindAsync(Guid id, LoyaltyDbContext db, IOptions<LoyaltyOptions> options,
        INotificationSink notifications, CancellationToken cancellationToken)
    {
        var cart = await db.Set<AbandonedCart>().FirstOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (cart is null) return Results.NotFound();
        var settings = options.Value;
        if (cart.ReminderCount >= settings.MaxReminders)
            return Results.Problem("سقف یادآوری این سبد پر شده است.", statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "abandoned.reminder_cap" });
        if (cart.LastRemindedAt is { } last && last.AddHours(settings.ReminderGapHours) > DateTimeOffset.UtcNow)
            return Results.Problem("برای ارسال یادآوری بعدی زود است.", statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "abandoned.reminder_too_soon" });

        cart.MarkReminded(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        if (cart.UserId is { } userId)
            await notifications.SendAsync(new NotificationMessage(NotificationChannel.InApp, userId.ToString(),
                "سبد خرید شما منتظر است", "کالاهای سبد شما هنوز رزرو نشده‌اند؛ سفارش را کامل کنید."),
                cancellationToken);
        return Results.Ok(new { reminders = cart.ReminderCount });
    }
}
