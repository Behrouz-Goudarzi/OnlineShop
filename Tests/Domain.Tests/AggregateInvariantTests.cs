using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Cart.Domain.Carts;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.StronglyTypeds;
using OnlineShop.Services.Engagement.Domain;
using OnlineShop.Services.Engagement.Domain.StronglyTypeds;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Database;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using OrderCatalogProductId = OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.CatalogProductId;
using EngagementCatalogProductId = OnlineShop.Services.Engagement.Domain.StronglyTypeds.CatalogProductId;

namespace OnlineShop.Domain.Tests;

public sealed class AggregateInvariantTests
{
    [Fact]
    public void ValueObjects_of_different_types_are_not_equal()
    {
        Assert.False(new SameValueObject("x").Equals(new OtherValueObject("x")));
    }

    [Fact]
    public void Product_bundle_requires_a_component()
    {
        Assert.Throws<InvalidOperationException>(() => Product.CreateBundle("Bundle", "Description", 10, []));
    }

    [Fact]
    public void Order_rejects_duplicate_product_and_invalid_transition()
    {
        var order = Order.Create("customer@example.com");
        var product = OrderCatalogProductId.From(Guid.NewGuid());
        order.AddLine(product, "Product", 10, 1);
        Assert.IsType<InvalidOperationException>(Record.Exception(() => order.AddLine(product, "Product", 10, 1)));
        order.Confirm();
        var illegal = Assert.Throws<OnlineShop.Shared.Seedwork.Errors.DomainException>(() => order.ChangeStatus(OrderStatus.Delivered));
        Assert.Equal(OnlineShop.Shared.Seedwork.Errors.ErrorCodes.OrderInvalidTransition, illegal.Code);
    }

    [Fact]
    public void Order_payment_lifecycle_guards_illegal_transitions_and_expires_only_after_deadline()
    {
        var order = Order.Create("customer@example.com");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "Product", 10, 1);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.Equal(OrderStatus.PendingPayment, order.Status);
        Assert.Throws<InvalidOperationException>(() => order.Expire(DateTimeOffset.UtcNow));
        order.Expire(DateTimeOffset.UtcNow.AddMinutes(6));
        Assert.Equal(OrderStatus.Expired, order.Status);
        Assert.Throws<OnlineShop.Shared.Seedwork.Errors.DomainException>(order.MarkPaid);

        var paid = Order.Create("customer@example.com");
        paid.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "Product", 10, 1);
        paid.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(5));
        paid.MarkPaid();
        paid.Refund();
        Assert.Equal(OrderStatus.Refunded, paid.Status);
    }

    [Fact]
    public void Order_shipping_requires_a_paired_method_and_zone()
    {
        var order = Order.Create("customer@example.com");
        order.AddLine(OrderCatalogProductId.From(Guid.NewGuid()), "Product", 10, 1);
        var method = Guid.NewGuid();
        var zone = Guid.NewGuid();
        var slot = Guid.NewGuid();

        var date = new DateOnly(2026, 12, 1);

        Assert.Throws<ArgumentException>(() => order.SetShipping(method, null, null, 5));
        Assert.Throws<ArgumentException>(() => order.SetShipping(null, zone, null, 5));
        Assert.Throws<ArgumentException>(() => order.SetShipping(null, null, slot, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => order.SetShipping(method, zone, null, -1));
        // A slot is offered on a date, so a slot without one cannot hold a place (§8).
        Assert.Throws<ArgumentException>(() => order.SetShipping(method, zone, slot, 5));
        Assert.Throws<ArgumentException>(() => order.SetShipping(method, zone, null, 5, date));

        order.SetShipping(method, zone, slot, 5, date);
        Assert.Equal<Guid?>(method, order.ShippingMethodId);
        Assert.Equal<Guid?>(zone, order.ShippingZoneId);
        Assert.Equal<Guid?>(slot, order.DeliverySlotId);
        Assert.Equal<DateOnly?>(date, order.DeliveryDate);
        Assert.Equal(5m, order.ShippingFee);

        order.Confirm();
        Assert.Throws<InvalidOperationException>(() => order.SetShipping(method, zone, slot, 5, date));
    }

    [Fact]
    public void Cart_uses_weight_default_step_limits_and_server_price()
    {
        var cart = Cart.Create(new OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds.CartId(Guid.NewGuid()));
        var product = new CatalogProductSnapshot(Guid.NewGuid(), "Weighted", 8m, 75, 500, 1000, true);
        var line = cart.Add(product, 75);
        Assert.Equal(75, line.Quantity);
        Assert.Equal(600m, line.Total);
        line = cart.Add(product, 500);
        Assert.Equal(575, line.Quantity);
        Assert.Equal(4600m, line.Total);
        Assert.Throws<ArgumentOutOfRangeException>(() => cart.Set(product, 576));
        Assert.Throws<ArgumentOutOfRangeException>(() => cart.Add(product, 1000));
        Assert.Throws<ArgumentOutOfRangeException>(() => cart.Add(product, 1));
        var emptyCart = Cart.Create(new OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds.CartId(Guid.NewGuid()));
        Assert.Throws<ArgumentOutOfRangeException>(() => emptyCart.Add(product, 1));
        var seventyFiveStepProduct = product with { ProductId = Guid.NewGuid(), MinimumQuantity = 500, Increment = 75 };
        var secondCart = Cart.Create(new OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds.CartId(Guid.NewGuid()));
        Assert.Equal(500, secondCart.Add(seventyFiveStepProduct, 500).Quantity);
        Assert.Equal(575, secondCart.Add(seventyFiveStepProduct, 75).Quantity);
    }

    [Fact]
    public void Journal_entry_must_balance_before_posting()
    {
        var entry = JournalEntry.Create(DateOnly.FromDateTime(DateTime.UtcNow), "Sale");
        entry.AddLine(AccountIdForTest(), 10, 0);
        // The rule is unchanged; the failure now carries the stable accounting.unbalanced code.
        var error = Assert.Throws<OnlineShop.Shared.Seedwork.Errors.DomainException>(entry.Post);
        Assert.Equal(OnlineShop.Shared.Seedwork.Errors.ErrorCodes.AccountingUnbalanced, error.Code);
    }

    [Fact]
    public void Payment_channel_requires_a_name_and_account()
    {
        Assert.Throws<ArgumentException>(() => PaymentChannel.Create(" ", PaymentChannelKind.OnlineGateway, null, null, default));
    }

    [Fact]
    public void Comment_rejects_empty_text()
    {
        Assert.Throws<ArgumentException>(() => ProductComment.Create(CustomerId.From(Guid.NewGuid()), EngagementCatalogProductId.From(Guid.NewGuid()), "Customer", " "));
    }

    [Fact]
    public async Task Domain_event_dispatcher_invokes_registered_handlers()
    {
        var handler = new TestEventHandler();
        var services = new ServiceCollection().AddSingleton<IDomainEventHandler<TestEvent>>(handler);
        await using var provider = services.BuildServiceProvider();
        await new DomainEventDispatcher(provider).DispatchAsync([new TestEvent(DateTimeOffset.UtcNow)]);
        Assert.True(handler.Handled);
    }

    private static OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds.AccountId AccountIdForTest() => OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds.AccountId.From(Guid.NewGuid());

    private sealed class SameValueObject(string value) : ValueObject
    {
        protected override IEnumerable<object?> GetEqualityComponents() { yield return value; }
    }
    private sealed class OtherValueObject(string value) : ValueObject
    {
        protected override IEnumerable<object?> GetEqualityComponents() { yield return value; }
    }

    private sealed record TestEvent(DateTimeOffset OccurredOn) : IDomainEvent;
    private sealed class TestEventHandler : IDomainEventHandler<TestEvent>
    {
        public bool Handled { get; private set; }
        public Task HandleAsync(TestEvent domainEvent, CancellationToken cancellationToken = default) { Handled = true; return Task.CompletedTask; }
    }
}
