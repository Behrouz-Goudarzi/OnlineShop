using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.ChangeOrderStatus;
internal static class ChangeOrderStatusHandler
{
    internal static async Task<IResult> HandleAsync(Guid orderId, ChangeOrderStatusRequest request, IOrdersDbContext db, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var order = await db.Set<Order>().FirstOrDefaultAsync(x => x.Id == OrderId.From(orderId), cancellationToken) ?? throw new KeyNotFoundException("Order not found.");
        if (!principal.IsInRole("BackOffice") && !principal.IsInRole("Admin"))
        {
            if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var customerId) || order.CustomerId != customerId)
                return Results.Forbid();
        }
        order.ChangeStatus(request.Status); await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(new ChangeOrderStatusResponse(order.Id.Value, order.Status.ToString()));
    }
}
