using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal static class ChangeOrderStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid orderId, ChangeOrderStatusRequest request, IOrdersDbContext db, CancellationToken cancellationToken)
    {
        var order = await db.Set<Order>().FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken) ?? throw new KeyNotFoundException("Order not found.");
        order.ChangeStatus(request.Status); await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeOrderStatusResponse(order.Id.Value, order.Status.ToString()));
    }
}
