namespace OnlineShop.Shared.Contracts;

/// <summary>Stock picture for one catalog product. Reserved quantity is held by open orders.</summary>
public sealed record ProductStock(Guid ProductId, decimal OnHand, decimal Reserved)
{
    public decimal Available => OnHand - Reserved;
}

/// <summary>Read side of Inventory. Catalog uses it so the storefront never offers a product it cannot ship.</summary>
public interface IStockAvailabilityReader
{
    Task<IReadOnlyDictionary<Guid, ProductStock>> GetAsync(IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken = default);
    Task<ProductStock> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Orders side of a settled payment. Payments owns the transaction record and calls this once the
/// gateway confirms, so order state stays owned by Orders.
/// </summary>
public interface IOrderPaymentSettler
{
    Task<OrderPaymentSettlementResult> MarkPaidAsync(Guid orderId, Guid paymentTransactionId,
        decimal amount, string currency, string reference,
        CancellationToken cancellationToken = default);
}

/// <summary>The durable Orders decision for a gateway-confirmed payment attempt.</summary>
public enum OrderPaymentSettlementResult
{
    SettledByThisPayment,
    AlreadySettledByThisPayment,
    AlreadySettledByDifferentPayment,
    LegacyAttributionUnknown,
    NotPayable
}

/// <summary>What Payments needs to know about an order before it opens a transaction.</summary>
public sealed record OrderPaymentInfo(Guid OrderId, decimal Amount, string Currency, string Status, bool Payable,
    Guid? CustomerId = null, Guid? SettledPaymentTransactionId = null);

/// <summary>Read side of Orders. A null result means the order does not exist or belongs to someone else.</summary>
public interface IOrderPaymentReader
{
    Task<OrderPaymentInfo?> GetAsync(Guid orderId, Guid? customerId, CancellationToken cancellationToken = default);
}
