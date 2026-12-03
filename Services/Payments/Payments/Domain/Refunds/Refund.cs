using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;

namespace OnlineShop.Services.Payments.Domain.Refunds;

/// <summary>
/// A refund against one order. The aggregate owns the money rule: the sum of succeeded refunds can
/// never exceed what the customer actually paid, and a retried request with the same idempotency key
/// returns the original row instead of moving money twice (D-15).
/// </summary>
internal sealed class Refund : AggregateRoot<RefundId>
{
    private Refund(RefundId id, Guid orderId, Guid? paymentTransactionId, Guid? returnRequestId, decimal amount, string currency,
        RefundDestination destination, string reason, string idempotencyKey, DateTimeOffset createdAt,
        Guid? recipientId, RefundDestination? requestedDestination) : base(id)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("A refund needs an order.", nameof(orderId));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "A refund must be positive.");
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("A refund needs an idempotency key.", nameof(idempotencyKey));

        OrderId = orderId;
        PaymentTransactionId = paymentTransactionId;
        ReturnRequestId = returnRequestId;
        RecipientId = recipientId;
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        Currency = string.IsNullOrWhiteSpace(currency) ? "IRR" : currency.Trim();
        Destination = destination;
        RequestedDestination = requestedDestination ?? destination;
        Reason = reason?.Trim() ?? string.Empty;
        IdempotencyKey = idempotencyKey.Trim();
        CreatedAt = createdAt;
        Status = RefundStatus.Requested;
    }

    private Refund() : base(default) { Currency = "IRR"; Reason = string.Empty; IdempotencyKey = string.Empty; }

    public Guid OrderId { get; }
    public Guid? PaymentTransactionId { get; }
    /// <summary>Immutable link for a Returns-owned logical refund; null for manual and historical refunds.</summary>
    public Guid? ReturnRequestId { get; }
    /// <summary>The recipient resolved when this refund intent was registered; null on historical rows.</summary>
    public Guid? RecipientId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; }
    public RefundDestination Destination { get; private set; }
    /// <summary>The original requested destination; null only for rows created before this snapshot existed.</summary>
    public RefundDestination? RequestedDestination { get; private set; }
    public string Reason { get; }
    public string IdempotencyKey { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? Reference { get; private set; }
    public string? FailureReason { get; private set; }
    public RefundStatus Status { get; private set; }

    public bool IsSucceeded => Status == RefundStatus.Succeeded;

    public static Refund Request(Guid orderId, Guid? paymentTransactionId, decimal amount, string currency,
        RefundDestination destination, string reason, string idempotencyKey, DateTimeOffset createdAt,
        Guid? recipientId = null, RefundDestination? requestedDestination = null, Guid? returnRequestId = null) =>
        new(RefundId.New(), orderId, paymentTransactionId, returnRequestId, amount, currency, destination, reason, idempotencyKey,
            createdAt, recipientId, requestedDestination);

    /// <summary>D-07 and §5: a refund can never take back more than the customer paid.</summary>
    public void EnsureWithinPaid(decimal paid, decimal alreadyRefunded)
    {
        if (paid <= 0)
            throw new InvalidOperationException("Nothing has been paid for this order, so nothing can be refunded.");
        if (Amount > paid - alreadyRefunded)
            throw new InvalidOperationException(
                $"A refund of {Amount} exceeds the {paid - alreadyRefunded} still refundable.");
    }

    public void Complete(string? reference, DateTimeOffset at)
    {
        if (Status == RefundStatus.Succeeded) return;
        if (Status == RefundStatus.Failed)
            throw new InvalidOperationException("A failed refund cannot be completed; request a new one.");
        Status = RefundStatus.Succeeded;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        CompletedAt = at;
    }

    /// <summary>Routes a definitely declined gateway refund to the wallet without claiming payment.</summary>
    public void RouteToWalletFallback(string? gatewayError)
    {
        if (Status != RefundStatus.Requested)
            throw new InvalidOperationException("Only a requested refund can fall back to the wallet.");
        Destination = RefundDestination.Wallet;
        FailureReason = string.IsNullOrWhiteSpace(gatewayError) ? null : gatewayError.Trim();
    }

    /// <summary>A wallet reference is recorded only after the wallet service confirms the credit.</summary>
    public void CompleteWalletCredit(string reference, DateTimeOffset at)
    {
        if (Destination != RefundDestination.Wallet)
            throw new InvalidOperationException("A refund must target the wallet before completing a wallet credit.");
        if (string.IsNullOrWhiteSpace(reference))
            throw new ArgumentException("A successful wallet credit needs its reference.", nameof(reference));
        Complete(reference, at);
    }

    /// <summary>Keeps an unresolved financial obligation open and visible for reconciliation.</summary>
    public void MarkPending(string reason)
    {
        if (Status != RefundStatus.Requested)
            throw new InvalidOperationException("Only a requested refund can remain pending.");
        if (string.IsNullOrWhiteSpace(FailureReason) && !string.IsNullOrWhiteSpace(reason))
            FailureReason = reason.Trim();
    }

    public void Fail(string reason, DateTimeOffset at)
    {
        if (Status != RefundStatus.Requested) return;
        Status = RefundStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        CompletedAt = at;
    }
}
