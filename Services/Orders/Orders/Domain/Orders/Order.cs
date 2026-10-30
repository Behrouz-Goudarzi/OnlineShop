using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.ValueObjects;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Domain.Orders;
internal sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];
    private Order(OrderId id, Guid? customerId, string customerName, DateTimeOffset createdAt) : base(id) { CustomerId = customerId; CustomerName = string.IsNullOrWhiteSpace(customerName) ? throw new ArgumentException("Customer name is required.") : customerName.Trim(); CreatedAt = createdAt; }
    private Order() : base(default) { CustomerName = string.Empty; }
    public string CustomerName { get; private set; }
    public Guid? CustomerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Currency Currency { get; private set; } = Currency.IRR;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public PaymentChannelId? PaymentChannelId { get; private set; }
    public Guid? ShippingMethodId { get; private set; }
    public Guid? ShippingZoneId { get; private set; }
    public Guid? DeliverySlotId { get; private set; }
    public decimal ShippingFee { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => _lines.Sum(x => x.Total) + ShippingFee;
    public static Order Create(Guid? customerId, string customerName) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow);
    public static Order Create(Guid? customerId, string customerName, Currency currency) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow) { Currency = currency };
    public static Order Create(string customerName) => Create(null, customerName);
    public void SetPaymentChannel(PaymentChannelId paymentChannelId) => PaymentChannelId = paymentChannelId.Value == Guid.Empty ? throw new ArgumentException("Payment channel is required.") : paymentChannelId;
    public void SetShipping(Guid? shippingMethodId, Guid? shippingZoneId, Guid? deliverySlotId, decimal shippingFee)
    { if (shippingFee < 0) throw new ArgumentOutOfRangeException(nameof(shippingFee)); ShippingMethodId = shippingMethodId; ShippingZoneId = shippingZoneId; DeliverySlotId = deliverySlotId; ShippingFee = shippingFee; }
    public void AddLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity, decimal discountPercent = 0)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed.");
        if (productId.Value == Guid.Empty || string.IsNullOrWhiteSpace(productName) || unitPrice < 0 || quantity <= 0) throw new ArgumentException("Invalid order line.");
        if (_lines.Any(x => x.ProductId == productId)) throw new InvalidOperationException("A product can only appear once in an order.");
        if (discountPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(discountPercent));
        _lines.Add(OrderLine.Create(productId, productName, unitPrice, quantity, discountPercent));
    }
    public void Confirm() { if (_lines.Count == 0) throw new InvalidOperationException("An order must contain at least one line."); if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be confirmed."); Status = OrderStatus.Confirmed; }
    public void ChangeStatus(OrderStatus status)
    {
        var allowed = Status switch
        {
            OrderStatus.Confirmed => status is OrderStatus.Processing or OrderStatus.Cancelled,
            OrderStatus.Processing => status is OrderStatus.Shipped or OrderStatus.Cancelled,
            OrderStatus.Shipped => status == OrderStatus.Delivered,
            OrderStatus.Delivered or OrderStatus.Cancelled => false,
            _ => false
        };
        if (!allowed) throw new InvalidOperationException("Invalid order status transition.");
        Status = status;
    }
}
