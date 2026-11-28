using OnlineShop.Services.Loyalty.Domain.AbandonedCarts.Enumerations;
using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Loyalty.Domain.AbandonedCarts;

/// <summary>
/// A cart that went quiet. The storefront reports activity; the worker decides when it is abandoned
/// and how many reminders it has had, so the recovery report is measured from real events.
/// </summary>
public sealed class AbandonedCart : AggregateRoot<Guid>
{
    private AbandonedCart() : base(default) { }

    private AbandonedCart(Guid id, string cartId, Guid? userId, decimal value, int lineCount,
        DateTimeOffset now) : base(id)
    {
        CartId = cartId;
        UserId = userId;
        Value = value;
        LineCount = lineCount;
        LastActivityAt = now;
        Status = AbandonedCartStatus.Open;
    }

    public string CartId { get; private set; } = string.Empty;
    public Guid? UserId { get; private set; }
    public decimal Value { get; private set; }
    public int LineCount { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public AbandonedCartStatus Status { get; private set; }
    public int ReminderCount { get; private set; }
    public DateTimeOffset? LastRemindedAt { get; private set; }
    public Guid? ConvertedOrderId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static AbandonedCart Capture(string cartId, Guid? userId, decimal value, int lineCount,
        DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(cartId)) throw new ArgumentException("The cart id is required.", nameof(cartId));
        return new AbandonedCart(Guid.NewGuid(), cartId, userId, value, lineCount, now) { CreatedAt = now };
    }

    public void Touch(decimal value, int lineCount, DateTimeOffset now)
    {
        Value = value;
        LineCount = lineCount;
        LastActivityAt = now;
        // A cart that came back to life is open again, so a later reminder is allowed.
        if (Status == AbandonedCartStatus.Closed) Status = AbandonedCartStatus.Open;
    }

    public void MarkReminded(DateTimeOffset now)
    {
        ReminderCount++;
        LastRemindedAt = now;
        Status = AbandonedCartStatus.Reminded;
    }

    public void Convert(Guid orderId, DateTimeOffset now)
    {
        ConvertedOrderId = orderId;
        Status = AbandonedCartStatus.Converted;
        LastActivityAt = now;
    }

    public void Close() => Status = AbandonedCartStatus.Closed;
}
