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
    public DateTimeOffset? PaymentExpiresAt { get; private set; }
    public string? IdempotencyKey { get; private set; }
    public Currency Currency { get; private set; } = Currency.IRR;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public PaymentChannelId? PaymentChannelId { get; private set; }
    public Guid? ShippingMethodId { get; private set; }
    public Guid? ShippingZoneId { get; private set; }
    public Guid? DeliverySlotId { get; private set; }
    public decimal ShippingFee { get; private set; }
    /// <summary>D-03: at most one coupon per order. The amount is spread across lines by the pricing engine.</summary>
    public decimal OrderDiscount { get; private set; }
    public Guid? CouponId { get; private set; }
    public string? CouponCode { get; private set; }
    /// <summary>
    /// When the order reached the customer. The return window (D-06) is counted from here, so the
    /// timestamp is written once, by the transition that delivers the order.
    /// </summary>
    public DateTimeOffset? DeliveredAt { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();
    public decimal Total => Math.Max(0, _lines.Sum(x => x.Total) - OrderDiscount + ShippingFee);
    public static Order Create(Guid? customerId, string customerName) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow);
    public static Order Create(Guid? customerId, string customerName, Currency currency) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow) { Currency = currency };
    public static Order Create(string customerName) => Create(null, customerName);
    public void SetPaymentChannel(PaymentChannelId paymentChannelId) => PaymentChannelId = paymentChannelId.Value == Guid.Empty ? throw new ArgumentException("Payment channel is required.") : paymentChannelId;
    public void SetIdempotencyKey(string key)
    { EnsureDraft(); if (string.IsNullOrWhiteSpace(key) || key.Length > 128) throw new ArgumentException("A valid idempotency key is required.", nameof(key)); IdempotencyKey = key.Trim(); }
    public void SetShipping(Guid? shippingMethodId, Guid? shippingZoneId, Guid? deliverySlotId, decimal shippingFee)
    {
        EnsureDraft();
        if (shippingFee < 0) throw new ArgumentOutOfRangeException(nameof(shippingFee));
        if (shippingMethodId.HasValue != shippingZoneId.HasValue)
            throw new ArgumentException("A shipping method and a shipping zone must be selected together.");
        if (deliverySlotId.HasValue && !shippingMethodId.HasValue)
            throw new ArgumentException("A delivery slot requires a shipping method.");
        ShippingMethodId = shippingMethodId;
        ShippingZoneId = shippingZoneId;
        DeliverySlotId = deliverySlotId;
        ShippingFee = shippingFee;
    }
    public void AddLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity,
        decimal discountPercent = 0, bool nonReturnable = false)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed.");
        if (productId.Value == Guid.Empty || string.IsNullOrWhiteSpace(productName) || unitPrice < 0 || quantity <= 0) throw new ArgumentException("Invalid order line.");
        if (_lines.Any(x => x.ProductId == productId)) throw new InvalidOperationException("A product can only appear once in an order.");
        if (discountPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(discountPercent));
        _lines.Add(OrderLine.Create(productId, productName, unitPrice, quantity, discountPercent, nonReturnable));
    }
    public void Confirm() => BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
    public void BeginPayment(DateTimeOffset expiresAt)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("An order must contain at least one line.");
        if (expiresAt <= DateTimeOffset.UtcNow) throw new ArgumentOutOfRangeException(nameof(expiresAt));
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.PendingPayment);
        PaymentExpiresAt = expiresAt;
        Status = OrderStatus.PendingPayment;
    }
    public void MarkPaid()
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Paid);
        Status = OrderStatus.Paid;
    }
    public void Expire(DateTimeOffset now)
    {
        if (PaymentExpiresAt is null || PaymentExpiresAt > now)
            throw new InvalidOperationException("Order is not eligible for expiration.");
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Expired);
        Status = OrderStatus.Expired;
    }
    public void Cancel()
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Canceled);
        Status = OrderStatus.Canceled;
    }
    public void Refund()
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Refunded);
        Status = OrderStatus.Refunded;
    }
    /// <summary>
    /// The only entry point the API uses to move an order. The target is normalized first, then
    /// checked against the single transition table, so an illegal jump cannot be persisted.
    /// </summary>
    public void ChangeStatus(OrderStatus status)
    {
        var target = OrderStatusMachine.Normalize(status);
        OrderStatusMachine.EnsureCanTransition(Status, target);
        Status = target;
        if (target == OrderStatus.Delivered && DeliveredAt is null) DeliveredAt = DateTimeOffset.UtcNow;
    }
    private void EnsureDraft() { if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed."); }
    /// <summary>
    /// Applies a validated coupon. The amount comes from the coupon module and is already clamped
    /// to the subtotal, so the total can never go negative (D-02).
    /// </summary>
    public void ApplyCoupon(Guid couponId, string code, decimal discount)
    {
        EnsureDraft();
        if (couponId == Guid.Empty) throw new ArgumentException("A coupon id is required.", nameof(couponId));
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("A coupon code is required.", nameof(code));
        if (discount <= 0) throw new ArgumentOutOfRangeException(nameof(discount));
        if (CouponId.HasValue) throw new InvalidOperationException("Only one coupon can be applied to an order.");
        var subtotal = _lines.Sum(x => x.Total);
        if (discount > subtotal) throw new ArgumentOutOfRangeException(nameof(discount), "The discount cannot exceed the subtotal.");
        CouponId = couponId;
        CouponCode = code.Trim().ToUpperInvariant();
        OrderDiscount = discount;
    }

}
