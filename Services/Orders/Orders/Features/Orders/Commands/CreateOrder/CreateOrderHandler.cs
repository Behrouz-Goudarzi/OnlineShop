using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Orders.Domain.Orders;
using System.Security.Claims;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderHandler
{
    internal static async Task<IResult> HandleAsync(CreateOrderRequest request, IOrdersDbContext db, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var customerName = principal.FindFirstValue(ClaimTypes.Email) ?? request.CustomerName;
        var order = Order.Create(customerName);
        foreach (var line in request.Lines) order.AddLine(line.ProductId, line.ProductName, line.UnitPrice, line.Quantity);
        if (request.PaymentChannelId.HasValue) order.SetPaymentChannel(request.PaymentChannelId.Value);
        if (request.Confirm) order.Confirm();
        db.Set<Order>().Add(order); await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/orders/{order.Id}", new CreateOrderResponse(order.Id, order.Status.ToString(), order.Total));
    }
}
