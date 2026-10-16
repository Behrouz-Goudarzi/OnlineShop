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
        Assert.Throws<InvalidOperationException>(() => order.ChangeStatus(OrderStatus.Delivered));
    }

    [Fact]
    public void Cart_rejects_quantity_outside_policy()
    {
        var cart = Cart.Create(new OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds.CartId(Guid.NewGuid()));
        var product = new CatalogProductSnapshot(Guid.NewGuid(), "Weighted", 0.01m, 100, 100, 1000, true);
        cart.Add(product, 100);
        Assert.Throws<ArgumentOutOfRangeException>(() => cart.Set(OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds.CatalogProductId.From(product.ProductId), 150));
    }

    [Fact]
    public void Journal_entry_must_balance_before_posting()
    {
        var entry = JournalEntry.Create(DateOnly.FromDateTime(DateTime.UtcNow), "Sale");
        entry.AddLine(AccountIdForTest(), 10, 0);
        Assert.Throws<InvalidOperationException>(entry.Post);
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
