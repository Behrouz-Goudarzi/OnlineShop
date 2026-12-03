using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Contracts;
using Xunit;
using OnlineShop.Services.Orders.Features.Orders.Fulfilment;
using OrderCatalogProductId = OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// §6 fulfilment: partial shipment, partial cancel, the timeline and the failed-delivery path.
/// IDs T-FUL-001 … T-FUL-009.
/// </summary>
public sealed class FulfilmentTests
{
    private static Order PaidOrder(decimal firstQuantity = 3, decimal secondQuantity = 2)
    {
        var order = Order.Create("مشتری آزمایشی");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "برنج ایرانی", 100_000, firstQuantity);
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "زعفران", 50_000, secondQuantity);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("admin-1");
        return order;
    }

    [Fact] // T-FUL-001
    public void Shipping_part_of_the_order_leaves_it_partially_shipped()
    {
        var order = PaidOrder();
        var first = order.Lines.First();

        order.ShipLine(first.Id.Value, 1, "warehouse-1", "پست", "TRK-1");

        Assert.Equal(OrderStatus.PartiallyShipped, order.Status);
        Assert.True(order.IsPartiallyShipped);
        Assert.Equal(1, first.ShippedQuantity);
        Assert.Equal(2, first.OutstandingQuantity);
        Assert.Equal("TRK-1", order.TrackingNumber);
    }

    [Fact] // T-FUL-001
    public void Shipping_every_line_completes_the_shipment()
    {
        var order = PaidOrder();
        foreach (var line in order.Lines.ToArray())
            order.ShipLine(line.Id.Value, line.Quantity, "warehouse-1");

        Assert.Equal(OrderStatus.Shipped, order.Status);
        Assert.False(order.IsPartiallyShipped);
        Assert.All(order.Lines, line => Assert.Equal(0, line.OutstandingQuantity));
    }

    [Fact] // T-FUL-002
    public void Shipping_more_than_is_outstanding_is_rejected()
    {
        var order = PaidOrder();
        var first = order.Lines.First();

        var error = Assert.Throws<DomainException>(() => order.ShipLine(first.Id.Value, 4, "warehouse-1"));

        Assert.Equal(ErrorCodes.OrderShipmentQuantityInvalid, error.Code);
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(0, first.ShippedQuantity);
    }

    [Fact] // T-FUL-003
    public void A_draft_order_cannot_be_shipped()
    {
        var order = Order.Create("مشتری آزمایشی");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "برنج ایرانی", 100_000, 1);

        var error = Assert.Throws<DomainException>(() => order.ShipLine(order.Lines.First().Id.Value, 1, "warehouse-1"));

        Assert.Equal(ErrorCodes.OrderInvalidTransition, error.Code);
    }

    [Fact] // T-FUL-004
    public void Cancelling_part_of_a_paid_order_reports_the_money_to_refund()
    {
        var order = PaidOrder();
        var first = order.Lines.First();

        order.CancelLine(first.Id.Value, 1, "admin-1", "ناموجود");

        Assert.Equal(OrderStatus.Processing, order.Status);
        Assert.Equal(1, first.CanceledQuantity);
        // 1 of 3 units of a 300,000 line → 100,000 back to the customer.
        Assert.Equal(100_000, order.CanceledLinesAmount);
    }

    [Fact]
    public void Partial_cancellation_restocks_only_quantities_accepted_in_this_operation()
    {
        var order = Order.Create("مشتری آزمایشی");
        var productA = Guid.NewGuid();
        var productB = Guid.NewGuid();
        var productC = Guid.NewGuid();
        order.AddLine(OrderCatalogProductId.From(productA), "کالای A", 10_000, 5);
        order.AddLine(OrderCatalogProductId.From(productB), "کالای B", 20_000, 4);
        order.AddLine(OrderCatalogProductId.From(productC), "کالای C", 30_000, 6);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("admin-1");
        var lineA = order.Lines.Single(line => line.ProductId.Value == productA);
        var lineB = order.Lines.Single(line => line.ProductId.Value == productB);
        var lineC = order.Lines.Single(line => line.ProductId.Value == productC);

        order.CancelLine(lineA.Id.Value, 2m, "admin-1");
        order.CancelLine(lineB.Id.Value, 1m, "admin-1");
        var canceledQuantitiesBefore = order.Lines.ToDictionary(line => line.Id.Value, line => line.CanceledQuantity);

        order.CancelLine(lineA.Id.Value, 1.5m, "admin-1");
        order.CancelLine(lineC.Id.Value, 2.25m, "admin-1");

        var restockLines = CancelOrderLinesEndpoint.BuildRestockLines(order, canceledQuantitiesBefore);

        Assert.Equal(3.5m, lineA.CanceledQuantity);
        Assert.Equal(2, restockLines.Length);
        Assert.Equal(1.5m, Assert.Single(restockLines, line => line.ProductId == productA).Quantity);
        Assert.Equal(2.25m, Assert.Single(restockLines, line => line.ProductId == productC).Quantity);
        Assert.DoesNotContain(restockLines, line => line.ProductId == productB);
    }

    [Fact] // T-FUL-005
    public void Cancelling_every_line_before_shipping_cancels_the_order()
    {
        var order = PaidOrder();
        foreach (var line in order.Lines.ToArray())
            order.CancelLine(line.Id.Value, line.Quantity, "admin-1");

        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Equal(order.Lines.Sum(line => line.Total), order.CanceledLinesAmount);
    }

    [Fact] // T-FUL-006
    public void Goods_that_already_shipped_cannot_be_cancelled()
    {
        var order = PaidOrder();
        var first = order.Lines.First();
        order.ShipLine(first.Id.Value, 3, "warehouse-1");

        var error = Assert.Throws<DomainException>(() => order.CancelLine(first.Id.Value, 1, "admin-1"));

        Assert.Equal(ErrorCodes.OrderCancelPartialNotAllowed, error.Code);
        Assert.Equal(409, error.StatusCode);
    }

    [Fact] // T-FUL-007
    public void A_failed_delivery_can_be_retried()
    {
        var order = PaidOrder();
        foreach (var line in order.Lines.ToArray())
            order.ShipLine(line.Id.Value, line.Quantity, "warehouse-1");

        order.RecordDeliveryFailure(DeliveryFailureReason.CourierFailure, "admin-1", "مرسوله برگشت خورد");

        Assert.Equal(OrderStatus.DeliveryFailed, order.Status);
        Assert.Equal(DeliveryFailureReason.CourierFailure, order.DeliveryFailure);

        order.ChangeStatus(OrderStatus.Shipped, "admin-1");
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact] // T-FUL-008
    public void A_note_is_kept_and_shown_in_the_timeline()
    {
        var order = PaidOrder();

        var note = order.AddNote("مشتری خواست بسته‌بندی هدیه شود.", "admin-1");

        Assert.Single(order.Notes);
        Assert.Equal("admin-1", note.Author);
        Assert.Contains(order.Timeline, entry => entry.Kind == OrderTimelineKind.Note && entry.Note == note.Text);
    }

    [Fact] // T-FUL-008
    public void An_empty_note_is_rejected()
    {
        var order = PaidOrder();

        var error = Assert.Throws<DomainException>(() => order.AddNote("   ", "admin-1"));

        Assert.Equal(ErrorCodes.OrderNoteInvalid, error.Code);
    }

    [Fact] // T-FUL-009
    public void Every_status_change_is_written_to_the_timeline_with_its_actor()
    {
        var order = PaidOrder();

        Assert.Contains(order.Timeline, entry => entry.Kind == OrderTimelineKind.Created);
        Assert.Contains(order.Timeline, entry => entry.ToStatus == OrderStatus.PendingPayment);
        var paid = Assert.Single(order.Timeline, entry => entry.ToStatus == OrderStatus.Paid);
        Assert.Equal("admin-1", paid.Actor);
        Assert.Equal(OrderStatus.PendingPayment, paid.FromStatus);
    }

    [Fact] // T-ACC-004
    public void A_line_keeps_the_tax_rate_that_was_charged_when_the_order_was_placed()
    {
        var order = Order.Create("مشتری آزمایشی");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "زعفران", 100_000, 2, taxRate: 0.09m, taxAmount: 16_514m);
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "برنج ایرانی", 100_000, 1, taxRate: 0.05m, taxAmount: 4_762m);

        // A later change to the configured rate must not restate an order that was already priced.
        Assert.Equal(0.09m, order.Lines.First().TaxRate);
        Assert.Equal(16_514m, order.Lines.First().TaxAmount);
        Assert.Equal(21_276m, order.TaxTotal);
    }
}
