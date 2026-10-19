using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Orders.Domain.Orders;
using System.Security.Claims;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Shared.Contracts;
namespace OnlineShop.Services.Orders.Features.Orders.Commands.CreateOrder;
internal static class CreateOrderHandler
{
    internal static async Task<IResult> HandleAsync(CreateOrderRequest request, IOrdersDbContext db, ClaimsPrincipal principal, IProductSnapshotReader products, CancellationToken cancellationToken)
    {
        var customerName = principal.FindFirstValue(ClaimTypes.Email) ?? request.CustomerName;
        var order = Order.Create(customerName);
        foreach (var line in request.Lines)
        {
            var product = await products.GetAsync(line.ProductId, cancellationToken) ?? throw new KeyNotFoundException("Product not found or unavailable.");
            order.AddLine(CatalogProductId.From(product.ProductId), product.Name, product.UnitPrice, line.Quantity);
        }
        if (request.PaymentChannelId.HasValue) order.SetPaymentChannel(PaymentChannelId.From(request.PaymentChannelId.Value));
        if (request.ShippingMethodId.HasValue || request.ShippingZoneId.HasValue || request.DeliverySlotId.HasValue || request.ShippingFee > 0)
            order.SetShipping(request.ShippingMethodId, request.ShippingZoneId, request.DeliverySlotId, request.ShippingFee);
        if (request.Confirm) order.Confirm();
        db.Set<Order>().Add(order); await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/orders/{order.Id.Value}", new CreateOrderResponse(order.Id.Value, order.Status.ToString(), order.Total, order.ShippingFee));
    }
}
