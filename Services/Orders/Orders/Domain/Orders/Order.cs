using System.ComponentModel.DataAnnotations;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Shared.Seedwork.ValueObjects;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
namespace OnlineShop.Services.Orders.Domain.Orders;
internal sealed class Order : AggregateRoot<OrderId>
{
    private readonly List<OrderLine> _lines = [];
    private readonly List<OrderTimelineEntry> _timeline = [];
    private readonly List<OrderNote> _notes = [];
    private Order(OrderId id, Guid? customerId, string customerName, DateTimeOffset createdAt) : base(id)
    {
        CustomerId = customerId;
        CustomerName = string.IsNullOrWhiteSpace(customerName) ? throw new ArgumentException("Customer name is required.") : customerName.Trim();
        CreatedAt = createdAt;
        StatusChangedAt = createdAt;
        _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.Created, null, OrderStatus.Draft, "system", null, createdAt));
    }
    private Order() : base(default) { CustomerName = string.Empty; }
    public string CustomerName { get; private set; }
    public long OrderNumber { get; private set; }
    public Guid? CustomerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    /// <summary>§6: when the order last changed status. The fulfilment SLA is measured from here.</summary>
    public DateTimeOffset StatusChangedAt { get; private set; }
    [Timestamp]
    public byte[] RowVersion { get; private set; } = [];
    public DateTimeOffset? PaymentExpiresAt { get; private set; }
    public string? IdempotencyKey { get; private set; }
    /// <summary>
    /// D-21: a hash of the request that first used <see cref="IdempotencyKey"/>. A later request with
    /// the same key but a different fingerprint is rejected as a reused key rather than answered
    /// with the first result, so a client can never receive an order it did not ask for.
    /// </summary>
    public string? RequestFingerprint { get; private set; }
    public Currency Currency { get; private set; } = Currency.IRR;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    public PaymentChannelId? PaymentChannelId { get; private set; }
    /// <summary>The immutable payment attempt that first settled this order; null on legacy or non-gateway settlements.</summary>
    public Guid? SettledPaymentTransactionId { get; private set; }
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
    /// <summary>§6: the courier or tracking reference captured with the last shipment.</summary>
    public string? Carrier { get; private set; }
    public string? TrackingNumber { get; private set; }
    /// <summary>§6: why the last delivery attempt failed, when it did.</summary>
    public DeliveryFailureReason? DeliveryFailure { get; private set; }
    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<OrderTimelineEntry> Timeline => _timeline.AsReadOnly();
    public IReadOnlyCollection<OrderNote> Notes => _notes.AsReadOnly();
    public decimal Total => Math.Max(0, _lines.Sum(x => x.Total) - OrderDiscount + ShippingFee);
    /// <summary>D-04: the tax part of the order, stored so a later rate change cannot rewrite an old invoice.</summary>
    public decimal TaxTotal => _lines.Sum(x => x.TaxAmount);
    /// <summary>Money the customer paid for goods that were cancelled before shipping (§6).</summary>
    public decimal CanceledLinesAmount => _lines.Sum(x => x.CanceledAmount);
    /// <summary>
    /// True while some goods are still waiting to leave the warehouse. It follows the status, so a
    /// shipped order whose remainder was cancelled is not reported as partial.
    /// </summary>
    public bool IsPartiallyShipped => Status == OrderStatus.PartiallyShipped;
    /// <summary>The day the chosen delivery slot was booked for. Null when no slot was chosen.</summary>
    public DateOnly? DeliveryDate { get; private set; }
    public static Order Create(Guid? customerId, string customerName) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow);
    public static Order Create(Guid? customerId, string customerName, Currency currency) => new(OrderId.New(), customerId, customerName, DateTimeOffset.UtcNow) { Currency = currency };
    public static Order Create(string customerName) => Create(null, customerName);
    public void SetPaymentChannel(PaymentChannelId paymentChannelId) => PaymentChannelId = paymentChannelId.Value == Guid.Empty ? throw new ArgumentException("Payment channel is required.") : paymentChannelId;
    public void SetIdempotencyKey(string key)
    { EnsureDraft(); if (string.IsNullOrWhiteSpace(key) || key.Length > 128) throw new ArgumentException("A valid idempotency key is required.", nameof(key)); IdempotencyKey = key.Trim(); }
    public void SetRequestFingerprint(string fingerprint)
    {
        EnsureDraft();
        if (string.IsNullOrWhiteSpace(fingerprint) || fingerprint.Length > 64)
            throw new ArgumentException("A valid request fingerprint is required.", nameof(fingerprint));
        RequestFingerprint = fingerprint.Trim();
    }
    public void SetShipping(Guid? shippingMethodId, Guid? shippingZoneId, Guid? deliverySlotId, decimal shippingFee,
        DateOnly? deliveryDate = null)
    {
        EnsureDraft();
        if (shippingFee < 0) throw new ArgumentOutOfRangeException(nameof(shippingFee));
        if (shippingMethodId.HasValue != shippingZoneId.HasValue)
            throw new ArgumentException("A shipping method and a shipping zone must be selected together.");
        if (deliverySlotId.HasValue && !shippingMethodId.HasValue)
            throw new ArgumentException("A delivery slot requires a shipping method.");
        // A slot is offered on a date, so a slot without a date cannot hold a place (§8).
        if (deliverySlotId.HasValue != deliveryDate.HasValue)
            throw new ArgumentException("A delivery slot and a delivery date must be selected together.");
        ShippingMethodId = shippingMethodId;
        ShippingZoneId = shippingZoneId;
        DeliverySlotId = deliverySlotId;
        DeliveryDate = deliveryDate;
        ShippingFee = shippingFee;
    }
    public void AddLine(CatalogProductId productId, string productName, decimal unitPrice, decimal quantity,
        decimal discountPercent = 0, bool nonReturnable = false, decimal taxRate = 0, decimal taxAmount = 0)
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be changed.");
        if (productId.Value == Guid.Empty || string.IsNullOrWhiteSpace(productName) || unitPrice < 0 || quantity <= 0) throw new ArgumentException("Invalid order line.");
        if (_lines.Any(x => x.ProductId == productId)) throw new InvalidOperationException("A product can only appear once in an order.");
        if (discountPercent is < 0 or > 100) throw new ArgumentOutOfRangeException(nameof(discountPercent));
        _lines.Add(OrderLine.Create(productId, productName, unitPrice, quantity, discountPercent, nonReturnable, taxRate, taxAmount));
    }
    public void Confirm() => BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
    public void BeginPayment(DateTimeOffset expiresAt)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("An order must contain at least one line.");
        if (expiresAt <= DateTimeOffset.UtcNow) throw new ArgumentOutOfRangeException(nameof(expiresAt));
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.PendingPayment);
        PaymentExpiresAt = expiresAt;
        Step(OrderStatus.PendingPayment, "system", null);
    }
    public void MarkPaid() => MarkPaid("system");
    public void MarkPaid(string actor)
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Paid);
        Step(OrderStatus.Paid, actor, null);
    }
    public void MarkPaid(Guid paymentTransactionId, string actor)
    {
        if (paymentTransactionId == Guid.Empty)
            throw new ArgumentException("A payment transaction id is required.", nameof(paymentTransactionId));
        if (SettledPaymentTransactionId is not null)
            throw new InvalidOperationException("The order already has a settled payment transaction.");
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Paid);
        SettledPaymentTransactionId = paymentTransactionId;
        Step(OrderStatus.Paid, actor, null);
    }
    public void Expire(DateTimeOffset now)
    {
        if (PaymentExpiresAt is null || PaymentExpiresAt > now)
            throw new InvalidOperationException("Order is not eligible for expiration.");
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Expired);
        Step(OrderStatus.Expired, "system", null);
    }
    public void Cancel() => Cancel("system");
    public void Cancel(string actor)
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Canceled);
        Step(OrderStatus.Canceled, actor, null);
    }
    public void Refund() => Refund("system");
    public void Refund(string actor)
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.Refunded);
        Step(OrderStatus.Refunded, actor, null);
    }
    /// <summary>
    /// The only entry point the API uses to move an order. The target is normalized first, then
    /// checked against the single transition table, so an illegal jump cannot be persisted.
    /// </summary>
    public void ChangeStatus(OrderStatus status) => ChangeStatus(status, "system");
    public void ChangeStatus(OrderStatus status, string actor)
    {
        var target = OrderStatusMachine.Normalize(status);
        OrderStatusMachine.EnsureCanTransition(Status, target);
        Step(target, actor, null);
    }
    /// <summary>
    /// §6 partial shipment: hands the given quantity of one line to the courier. The order status
    /// follows the lines: everything shipped is <see cref="OrderStatus.Shipped"/>, anything less is
    /// <see cref="OrderStatus.PartiallyShipped"/>.
    /// </summary>
    public void ShipLine(Guid orderLineId, decimal quantity, string actor, string? carrier = null, string? trackingNumber = null)
    {
        EnsureFulfilmentOpen();
        var line = FindLine(orderLineId);
        line.Ship(quantity);
        if (!string.IsNullOrWhiteSpace(carrier)) Carrier = carrier.Trim();
        if (!string.IsNullOrWhiteSpace(trackingNumber)) TrackingNumber = trackingNumber.Trim();
        _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.LineShipped, Status, null, actor,
            $"{line.ProductName}: {quantity}", DateTimeOffset.UtcNow));
        RecomputeAfterFulfilmentChange(actor);
    }
    /// <summary>
    /// §6 partial cancel: cancels goods that have not shipped. The returned money is
    /// <see cref="CanceledLinesAmount"/>, which the caller refunds through the payment module.
    /// </summary>
    public void CancelLine(Guid orderLineId, decimal quantity, string actor, string? reason = null)
    {
        EnsureFulfilmentOpen();
        var line = FindLine(orderLineId);
        line.Cancel(quantity);
        _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.LineCanceled, Status, null, actor,
            $"{line.ProductName}: {quantity}{(string.IsNullOrWhiteSpace(reason) ? string.Empty : $" — {reason.Trim()}")}",
            DateTimeOffset.UtcNow));
        RecomputeAfterFulfilmentChange(actor);
    }
    /// <summary>§6: a courier failure, a lost parcel or a refused cash-on-delivery parcel.</summary>
    public void RecordDeliveryFailure(DeliveryFailureReason reason, string actor, string? note = null)
    {
        OrderStatusMachine.EnsureCanTransition(Status, OrderStatus.DeliveryFailed);
        DeliveryFailure = reason;
        _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.DeliveryFailed, Status, OrderStatus.DeliveryFailed,
            actor, note, DateTimeOffset.UtcNow));
        Step(OrderStatus.DeliveryFailed, actor, null, recordTimeline: false);
    }
    /// <summary>§6: a free-text note. It is also a timeline row so the history reads in one list.</summary>
    public OrderNote AddNote(string text, string actor)
    {
        var note = OrderNote.Create(text, actor, DateTimeOffset.UtcNow);
        _notes.Add(note);
        _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.Note, Status, Status, actor, note.Text, note.CreatedAt));
        return note;
    }
    private OrderLine FindLine(Guid orderLineId)
    {
        var line = _lines.FirstOrDefault(x => x.Id.Value == orderLineId);
        if (line is null)
            throw new DomainException(ErrorCodes.ResourceNotFound, "قلم سفارش پیدا نشد.", 404);
        return line;
    }
    /// <summary>Only an order that has been paid and not yet closed can be shipped or partly cancelled.</summary>
    private void EnsureFulfilmentOpen()
    {
        if (Status is OrderStatus.Canceled or OrderStatus.Cancelled or OrderStatus.Expired or OrderStatus.Refunded
            or OrderStatus.Delivered or OrderStatus.Draft or OrderStatus.PendingPayment)
            throw new DomainException(ErrorCodes.OrderInvalidTransition,
                $"سفارش در وضعیت «{OrderStatusMachine.Label(Status)}» قابل ارسال یا لغو جزئی نیست.", 409);
    }
    private void RecomputeAfterFulfilmentChange(string actor)
    {
        if (_lines.Count == 0) return;
        if (_lines.All(line => line.IsFullyShipped)) { MoveTo(OrderStatus.Shipped, actor); return; }
        if (_lines.All(line => line.IsFullyClosed))
        {
            MoveTo(_lines.Any(line => line.ShippedQuantity > 0) ? OrderStatus.Shipped : OrderStatus.Canceled, actor);
            return;
        }
        MoveTo(_lines.Any(line => line.ShippedQuantity > 0) ? OrderStatus.PartiallyShipped : OrderStatus.Processing, actor);
    }
    /// <summary>Moves through <see cref="OrderStatus.Processing"/> when the order was still only paid.</summary>
    private void MoveTo(OrderStatus target, string actor)
    {
        if (Status == target) return;
        if (!OrderStatusMachine.CanTransition(Status, target) && Status == OrderStatus.Paid)
            Step(OrderStatus.Processing, actor, null);
        if (Status == target) return;
        OrderStatusMachine.EnsureCanTransition(Status, target);
        Step(target, actor, null);
    }
    private void Step(OrderStatus target, string actor, string? note, bool recordTimeline = true)
    {
        var from = Status;
        Status = target;
        StatusChangedAt = DateTimeOffset.UtcNow;
        if (target == OrderStatus.Delivered && DeliveredAt is null) DeliveredAt = StatusChangedAt;
        if (recordTimeline)
            _timeline.Add(OrderTimelineEntry.Create(OrderTimelineKind.StatusChanged, from, target, actor, note, StatusChangedAt));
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
