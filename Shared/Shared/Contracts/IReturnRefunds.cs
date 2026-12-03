namespace OnlineShop.Shared.Contracts;

/// <summary>Server-approved refund facts supplied by the Returns module.</summary>
public sealed record ReturnRefundRequest(
    Guid ReturnRequestId,
    Guid OrderId,
    Guid? RecipientId,
    decimal Amount,
    string Currency,
    string Destination,
    string IdempotencyKey);

/// <summary>Persisted Payments view used by Returns to prove a financial outcome.</summary>
public sealed record ReturnRefundEvidence(
    Guid RefundId,
    Guid ReturnRequestId,
    Guid OrderId,
    Guid? RecipientId,
    decimal Amount,
    string Currency,
    string RequestedDestination,
    string ActualDestination,
    string Status,
    string? Reference,
    DateTimeOffset? CompletedAt);

public sealed record ReturnRefundRequestResult(string? ErrorCode, ReturnRefundEvidence? Refund);

/// <summary>Returns may request one linked refund through the explicit financial command.</summary>
public interface IReturnRefundRequester
{
    Task<ReturnRefundRequestResult> RequestAsync(ReturnRefundRequest request, CancellationToken cancellationToken = default);
}

/// <summary>Read-only persisted Payments evidence used when finalizing a return.</summary>
public interface IReturnRefundEvidenceReader
{
    Task<ReturnRefundEvidence?> FindAsync(Guid returnRequestId, CancellationToken cancellationToken = default);
}
