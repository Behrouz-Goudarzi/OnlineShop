using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Contracts;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal static class ChangeOrderStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid orderId, ChangeOrderStatusRequest request, IOrdersDbContext db, ClaimsPrincipal principal, IInventoryReservationService reservations, ICouponService coupons, CancellationToken cancellationToken)
    {
        var order = await db.Set<Order>().FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken) ?? throw new KeyNotFoundException("Order not found.");
        if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
        {
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId) || order.CustomerId != customerId)
                return Results.Forbid();
        }
        order.ChangeStatus(request.Status); await db.SaveChangesAsync(cancellationToken);

        // Closing an order must give the held stock back; a paid order turns the hold into a real movement.
        if (order.Status is OrderStatus.Canceled or OrderStatus.Cancelled or OrderStatus.Expired)
        {
            await reservations.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
            await coupons.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
        }
        else if (order.Status == OrderStatus.Paid)
            await reservations.ConsumeAsync(order.Id.Value, cancellationToken);

        return Results.Ok(new ChangeOrderStatusResponse(order.Id.Value, order.Status.ToString()));
    }
}
