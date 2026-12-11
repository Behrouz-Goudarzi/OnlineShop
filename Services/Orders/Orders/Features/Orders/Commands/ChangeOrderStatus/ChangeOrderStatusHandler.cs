using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Transactions;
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
        var targetStatus = OrderStatusMachine.Normalize(request.Status);
        var concurrencyConflict = false;
        using (var scope = new TransactionScope(TransactionScopeOption.Required,
                   new TransactionOptions { IsolationLevel = System.Transactions.IsolationLevel.ReadCommitted },
                   TransactionScopeAsyncFlowOption.Enabled))
        {
            var order = await db.Set<Order>().Include(x => x.Lines).Include(x => x.Timeline)
                .FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken)
                ?? throw new KeyNotFoundException("Order not found.");
            if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
            {
                if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId) || order.CustomerId != customerId)
                    return Results.Forbid();
            }

            if (OrderStatusMachine.IsReplay(order.Status, targetStatus))
            {
                scope.Complete();
                return Results.Ok(new ChangeOrderStatusResponse(order.Id.Value, targetStatus.ToString()));
            }

            var wasPaid = order.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.PartiallyShipped
                or OrderStatus.Shipped or OrderStatus.DeliveryFailed;
            order.ChangeStatus(targetStatus, FulfilmentActor.Resolve(principal));
            try
            {
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                concurrencyConflict = true;
            }

            if (!concurrencyConflict)
            {
                // Keep the status and its database-backed effects in the same ambient transaction.
                if (order.Status is OrderStatus.Canceled or OrderStatus.Cancelled or OrderStatus.Expired)
                {
                    await reservations.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
                    await coupons.ReleaseAsync(order.Id.Value, $"order-{order.Status}", cancellationToken);
                    if (order.DeliverySlotId is { } slotId && order.DeliveryDate is { } deliveryDate)
                        await slotCapacity.ReleaseAsync(slotId, deliveryDate, cancellationToken);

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
                    await invoices.IssueAsync(InvoiceRequestFactory.From(order, DateTimeOffset.UtcNow), cancellationToken);
                }

                scope.Complete();
            }
        }

        if (concurrencyConflict)
        {
            var currentStatus = await db.Set<Order>().AsNoTracking()
                .Where(item => item.Id == OrderId.From(orderId))
                .Select(item => (OrderStatus?)item.Status)
                .SingleOrDefaultAsync(cancellationToken);
            if (currentStatus.HasValue && OrderStatusMachine.Normalize(currentStatus.Value) == targetStatus)
                return Results.Ok(new ChangeOrderStatusResponse(orderId, targetStatus.ToString()));
            return Results.Conflict();
        }

        return Results.Ok(new ChangeOrderStatusResponse(orderId, targetStatus.ToString()));
    }
}
