using OnlineShop.Services.Inventory.Domain.Outbox;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Stock;
using OnlineShop.Services.Inventory.Domain.Transfers;
using OnlineShop.Services.Inventory.Domain.Transfers.Enumerations;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// Pending test IDs turned into real tests: T-INV-005 (a partly received or cancelled transfer never
/// loses or duplicates stock), T-INV-006 (one waiting row per customer and product, notified once),
/// plus the outbox contract that keeps a failed notification from being lost.
/// </summary>
public sealed class InventoryTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
    private static readonly CatalogProductId Product = CatalogProductId.From(Guid.Parse("33333333-3333-3333-3333-333333333333"));
    private static readonly StockLocationId From = StockLocationId.New();
    private static readonly StockLocationId To = StockLocationId.New();

    private static StockTransfer ShippedTransfer(decimal quantity = 10)
    {
        var transfer = StockTransfer.Request(From, To, "انتقال آزمایشی");
        transfer.AddLine(Product, quantity);
        transfer.Ship(Now);
        return transfer;
    }

    [Fact] // T-INV-005
    public void A_transfer_needs_two_different_locations()
    {
        Assert.Throws<ArgumentException>(() => StockTransfer.Request(From, From, null));
    }

    [Fact] // T-INV-005
    public void A_transfer_cannot_ship_without_lines()
    {
        var transfer = StockTransfer.Request(From, To, null);

        Assert.Throws<InvalidOperationException>(() => transfer.Ship(Now));
    }

    [Fact] // T-INV-005
    public void A_partial_receipt_leaves_the_remainder_outstanding()
    {
        var transfer = ShippedTransfer(10);

        transfer.Receive([(Product.Value, 4m)], Now);

        Assert.Equal(StockTransferStatus.PartiallyReceived, transfer.Status);
        Assert.Equal(6m, transfer.Lines[0].Outstanding);
        Assert.Null(transfer.CompletedAt);
    }

    [Fact] // T-INV-005
    public void The_second_receipt_completes_the_transfer()
    {
        var transfer = ShippedTransfer(10);
        transfer.Receive([(Product.Value, 4m)], Now);

        transfer.Receive([(Product.Value, 6m)], Now);

        Assert.Equal(StockTransferStatus.Received, transfer.Status);
        Assert.Equal(0m, transfer.Lines[0].Outstanding);
        Assert.Equal(Now, transfer.CompletedAt);
    }

    [Fact] // T-INV-005
    public void Receiving_more_than_was_sent_is_rejected()
    {
        var transfer = ShippedTransfer(5);

        Assert.Throws<ArgumentOutOfRangeException>(() => transfer.Receive([(Product.Value, 6m)], Now));
    }

    [Fact] // T-INV-005
    public void Receiving_a_product_that_is_not_in_the_transfer_is_rejected()
    {
        var transfer = ShippedTransfer(5);
        var stranger = Guid.Parse("44444444-4444-4444-4444-444444444444");

        Assert.Throws<ArgumentException>(() => transfer.Receive([(stranger, 1m)], Now));
    }

    [Fact] // T-INV-005
    public void Cancelling_after_shipping_keeps_the_outstanding_goods_visible()
    {
        var transfer = ShippedTransfer(10);
        transfer.Receive([(Product.Value, 3m)], Now);

        transfer.Cancel();

        Assert.Equal(StockTransferStatus.Cancelled, transfer.Status);
        // The 7 units still on the road are the ones the cancel handler returns to the source.
        Assert.Equal(7m, transfer.Lines[0].Outstanding);
    }

    [Fact] // T-INV-005
    public void A_completed_transfer_cannot_be_cancelled()
    {
        var transfer = ShippedTransfer(2);
        transfer.Receive([(Product.Value, 2m)], Now);

        Assert.Throws<InvalidOperationException>(() => transfer.Cancel());
    }

    [Fact] // T-INV-005
    public void Lines_cannot_be_added_after_shipping()
    {
        var transfer = ShippedTransfer(2);

        Assert.Throws<InvalidOperationException>(() => transfer.AddLine(CatalogProductId.From(Guid.NewGuid()), 1m));
    }

    [Fact] // T-INV-005
    public void The_same_product_cannot_appear_twice()
    {
        var transfer = StockTransfer.Request(From, To, null);
        transfer.AddLine(Product, 1m);

        Assert.Throws<InvalidOperationException>(() => transfer.AddLine(Product, 2m));
    }

    [Fact] // T-INV-006
    public void A_back_in_stock_subscription_normalises_the_email()
    {
        var subscription = BackInStockSubscription.Create(Product, "  Customer@Example.COM ", Now);

        Assert.Equal("customer@example.com", subscription.Email);
        Assert.True(subscription.IsPending);
    }

    [Fact] // T-INV-006
    public void A_back_in_stock_subscription_rejects_an_invalid_email()
    {
        Assert.Throws<ArgumentException>(() => BackInStockSubscription.Create(Product, "not-an-email", Now));
    }

    [Fact] // T-INV-006
    public void A_notified_subscription_stops_waiting()
    {
        var subscription = BackInStockSubscription.Create(Product, "a@b.ir", Now);

        subscription.MarkNotified(Now.AddMinutes(5));

        Assert.False(subscription.IsPending);
        Assert.Equal(Now.AddMinutes(5), subscription.NotifiedAt);
    }

    [Fact]
    public void An_outbox_message_starts_pending_and_is_closed_when_processed()
    {
        var message = OutboxMessage.Create("LowStock", "payload", Now);
        Assert.True(message.IsPending);

        message.MarkProcessed(Now.AddSeconds(1));

        Assert.False(message.IsPending);
        Assert.Null(message.LastError);
    }

    [Fact]
    public void A_failed_outbox_message_keeps_its_error_and_stays_pending()
    {
        var message = OutboxMessage.Create("BackInStock", "payload", Now);

        message.MarkFailed(new string('x', 2000));

        Assert.True(message.IsPending);
        Assert.Equal(1, message.Attempts);
        Assert.Equal(1000, message.LastError!.Length);
    }

    [Fact]
    public void Releasing_a_reservation_twice_is_safe()
    {
        var reservation = StockReservation.Create(Guid.NewGuid(), Product, 3m, Now.AddMinutes(15), Now);

        reservation.Release(Now.AddMinutes(1));
        reservation.Release(Now.AddMinutes(2));

        Assert.False(reservation.IsActive);
        Assert.Equal(Now.AddMinutes(1), reservation.ClosedAt);
    }

    [Fact]
    public void A_consumed_reservation_cannot_be_consumed_again()
    {
        var reservation = StockReservation.Create(Guid.NewGuid(), Product, 3m, Now.AddMinutes(15), Now);
        reservation.Consume(Now.AddMinutes(1));

        Assert.Throws<InvalidOperationException>(() => reservation.Consume(Now.AddMinutes(2)));
    }
}
