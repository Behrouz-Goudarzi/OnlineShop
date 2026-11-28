namespace OnlineShop.Shared.Contracts;

/// <summary>One order line as the returns module needs it: what was bought and what was paid for it.</summary>
public sealed record OrderReturnLine(
    Guid ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    /// <summary>Gross minus the line discount, in whole Rial.</summary>
    decimal PaidLineTotal,
    /// <summary>D-06: the policy that applied at purchase time.</summary>
    bool NonReturnable = false);

/// <summary>
/// Everything the returns module needs from an order. It is a read-only snapshot so Returns never
/// references the Orders domain or its persistence (module boundary rule).
/// </summary>
public sealed record OrderReturnSnapshot(
    Guid OrderId,
    Guid? CustomerId,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeliveredAt,
    string CurrencyCode,
    decimal ShippingFee,
    decimal OrderDiscount,
    IReadOnlyList<OrderReturnLine> Lines);

public interface IOrderReturnReader
{
    /// <summary>
    /// Returns null when the order does not exist, or when <paramref name="customerId"/> is supplied
    /// and the order belongs to someone else. That is the IDOR guard for the customer endpoints.
    /// </summary>
    Task<OrderReturnSnapshot?> GetAsync(Guid orderId, Guid? customerId, CancellationToken cancellationToken = default);
}
