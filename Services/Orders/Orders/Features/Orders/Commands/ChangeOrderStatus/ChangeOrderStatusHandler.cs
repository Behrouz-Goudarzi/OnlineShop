using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Fulfilment;
using OnlineShop.Shared.Contracts;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal static class ChangeOrderStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid orderId, ChangeOrderStatusRequest request, IOrdersDbContext db, ClaimsPrincipal principal, IInventoryReservationService reservations, IShippingSlotReserver slotCapacity, ICouponService coupons, IRestockService restock, ISalesInvoiceService invoices, CancellationToken cancellationToken)
    {
        var order = await db.Set<Order>().Include(x => x.Lines).Include(x => x.Timeline)
            .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken) ?? throw new KeyNotFoundException("Order not found.");
        if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
        {
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId) || order.CustomerId != customerId)
                return Results.Forbid();
        }

        var wasPaid = order.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.PartiallyShipped
            or OrderStatus.Shipped or OrderStatus.DeliveryFailed;
        order.ChangeStatus(request.Status, FulfilmentActor.Resolve(principal));
        await db.SaveChangesAsync(cancellationToken);

        // Closing an order must give the held stock back; a paid order turns the hold into a real movement.
        if (order.Status is OrderStatus.Canceled or OrderStatus.Cancelled or OrderStatus.Expired)
        {
            await reservations.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
            await coupons.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
            // §8: the delivery place goes back to the slot with the stock hold.
            if (order.DeliverySlotId is { } slotId && order.DeliveryDate is { } deliveryDate)
                await slotCapacity.ReleaseAsync(slotId, deliveryDate, cancellationToken);

            // §6: goods that were paid for but never shipped go back into stock as ledger movements.
            if (wasPaid)
            {
                var restockLines = order.Lines
                    .Where(line => line.OutstandingQuantity > 0)
                    .Select(line => new RestockLine(line.ProductId.Value, line.OutstandingQuantity))
                    .ToArray();
                if (restockLines.Length > 0)
                    await restock.RestockAsync(order.Id.Value, restockLines, "order-canceled", cancellationToken);
            }
        }
        else if (order.Status == OrderStatus.Paid)
        {
            await reservations.ConsumeAsync(order.Id.Value, cancellationToken);
            // §7: an order marked paid by hand still gets its invoice and journal entry.
            await invoices.IssueAsync(InvoiceRequestFactory.From(order, DateTimeOffset.UtcNow), cancellationToken);
        }

        return Results.Ok(new ChangeOrderStatusResponse(order.Id.Value, order.Status.ToString()));
    }
}
