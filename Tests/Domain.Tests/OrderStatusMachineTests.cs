using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;
using Xunit;
using OrderCatalogProductId = OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId;

namespace OnlineShop.Domain.Tests;

public sealed class OrderStatusMachineTests
{
    private static Order NewOrder()
    {
        var order = Order.Create("مشتری آزمایشی");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "برنج ایرانی", 100_000, 1);
        return order;
    }

    [Fact]
    public void HappyPathDraftToDeliveredIsAllowed()
    {
        var order = NewOrder();
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid();
        order.ChangeStatus(OrderStatus.Processing);
        order.ChangeStatus(OrderStatus.Shipped);
        order.ChangeStatus(OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Delivered, order.Status);
    }

    [Theory]
    [InlineData((int)OrderStatus.Draft, (int)OrderStatus.Paid)]
    [InlineData((int)OrderStatus.Draft, (int)OrderStatus.Shipped)]
    [InlineData((int)OrderStatus.PendingPayment, (int)OrderStatus.Shipped)]
    [InlineData((int)OrderStatus.Paid, (int)OrderStatus.Shipped)]
    [InlineData((int)OrderStatus.Paid, (int)OrderStatus.Delivered)]
    [InlineData((int)OrderStatus.Expired, (int)OrderStatus.Paid)]
    [InlineData((int)OrderStatus.Canceled, (int)OrderStatus.Paid)]
    [InlineData((int)OrderStatus.Refunded, (int)OrderStatus.Paid)]
    public void IllegalTransitionsAreRejectedWithTheStableCode(int fromValue, int toValue)
    {
        var from = (OrderStatus)fromValue;
        var to = (OrderStatus)toValue;
        var order = MoveTo(from);

        var error = Assert.Throws<DomainException>(() => order.ChangeStatus(to));

        Assert.Equal(ErrorCodes.OrderInvalidTransition, error.Code);
        Assert.Equal(409, error.StatusCode);
        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void LegacyCancelledValueIsStoredAsCanceled()
    {
        var order = NewOrder();
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));

        order.ChangeStatus(OrderStatus.Cancelled);

        Assert.Equal(OrderStatus.Canceled, order.Status);
        Assert.Equal(9, (int)order.Status);
    }

    [Theory]
    [InlineData((int)OrderStatus.Paid, (int)OrderStatus.Paid)]
    [InlineData((int)OrderStatus.Cancelled, (int)OrderStatus.Canceled)]
    public void Same_normalized_status_is_a_replay(int currentValue, int targetValue)
    {
        Assert.True(OrderStatusMachine.IsReplay((OrderStatus)currentValue, (OrderStatus)targetValue));
    }

    [Fact]
    public void Different_status_is_not_a_replay()
    {
        Assert.False(OrderStatusMachine.IsReplay(OrderStatus.Paid, OrderStatus.Expired));
    }

    [Fact]
    public void DeliveredOrderCanOnlyBeRefunded()
    {
        var order = MoveTo(OrderStatus.Delivered);

        Assert.Throws<DomainException>(() => order.ChangeStatus(OrderStatus.Processing));
        order.Refund();

        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void PaidOrderCanBeCanceledBeforeShipping()
    {
        var order = MoveTo(OrderStatus.Paid);

        order.Cancel();

        Assert.Equal(OrderStatus.Canceled, order.Status);
    }

    [Fact]
    public void ShippedOrderCannotBeCanceledDirectly()
    {
        var order = MoveTo(OrderStatus.Shipped);

        var error = Assert.Throws<DomainException>(order.Cancel);

        Assert.Equal(ErrorCodes.OrderInvalidTransition, error.Code);
    }

    private static Order MoveTo(OrderStatus status)
    {
        var order = NewOrder();
        switch (status)
        {
            case OrderStatus.Draft:
                return order;
            case OrderStatus.PendingPayment:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                return order;
            case OrderStatus.Paid:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                order.MarkPaid();
                return order;
            case OrderStatus.Processing:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                order.MarkPaid();
                order.ChangeStatus(OrderStatus.Processing);
                return order;
            case OrderStatus.Shipped:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                order.MarkPaid();
                order.ChangeStatus(OrderStatus.Processing);
                order.ChangeStatus(OrderStatus.Shipped);
                return order;
            case OrderStatus.Delivered:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                order.MarkPaid();
                order.ChangeStatus(OrderStatus.Processing);
                order.ChangeStatus(OrderStatus.Shipped);
                order.ChangeStatus(OrderStatus.Delivered);
                return order;
            case OrderStatus.Expired:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(1));
                order.Expire(DateTimeOffset.UtcNow.AddMinutes(2));
                return order;
            case OrderStatus.Canceled:
                order.Cancel();
                return order;
            case OrderStatus.Refunded:
                order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
                order.MarkPaid();
                order.Refund();
                return order;
            default:
                throw new ArgumentOutOfRangeException(nameof(status), status, null);
        }
    }
}
