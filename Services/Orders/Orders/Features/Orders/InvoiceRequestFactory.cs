using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders;

/// <summary>
/// Builds the invoice snapshot from an order that has just been paid. The order is the owner of the
/// money; Accounting only receives this snapshot, so it never reads the order tables (§7).
/// </summary>
internal static class InvoiceRequestFactory
{
    internal static IssueSalesInvoiceRequest From(Order order, DateTimeOffset paidAt) =>
        new(order.Id.Value,
            order.CustomerId,
            order.CustomerName,
            order.Currency.Code,
            order.Lines.Sum(line => line.Gross),
            order.OrderDiscount + order.Lines.Sum(line => line.Discount),
            order.ShippingFee,
            order.TaxTotal,
            order.Total,
            paidAt,
            order.Lines.Select(line => new InvoiceLineInput(line.ProductId.Value, line.ProductName, line.Quantity,
                line.UnitPrice, line.Discount, line.TaxRate, line.TaxAmount, line.Total)).ToArray());
}
