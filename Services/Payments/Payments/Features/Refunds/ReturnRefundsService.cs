using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Refunds;

/// <summary>Payments-side adapter for the trusted Returns module contract.</summary>
internal sealed class ReturnRefundsService(RefundService refunds, PaymentsDbContext db, IOrderPaymentReader orders)
    : IReturnRefundRequester, IReturnRefundEvidenceReader
{
    public async Task<ReturnRefundRequestResult> RequestAsync(ReturnRefundRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.ReturnRequestId == Guid.Empty || request.OrderId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.IdempotencyKey) || request.IdempotencyKey.Trim().Length > 128)
            return new("payment.return_refund_invalid", null);

        var order = await orders.GetAsync(request.OrderId, null, cancellationToken);
        if (order is null || order.CustomerId != request.RecipientId
            || order.SettledPaymentTransactionId is not { } settledPaymentId || settledPaymentId == Guid.Empty)
            return new("payment.return_refund_invalid", null);

        var destination = request.Destination switch
        {
            "Wallet" => RefundDestination.Wallet,
            "OriginalGateway" => RefundDestination.Gateway,
            _ => (RefundDestination?)null
        };
        if (destination is null || !SupportedCurrency(request.Currency)
            || !string.Equals(order.Currency, request.Currency.Trim(), StringComparison.OrdinalIgnoreCase)
            || request.Amount <= 0
            || request.Amount != decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero))
            return new("payment.return_refund_invalid", null);

        var registration = await refunds.RegisterAsync(request.OrderId, request.Amount, destination.Value,
            request.Currency, $"Return {request.ReturnRequestId:N}", request.IdempotencyKey,
            order.CustomerId, settledPaymentId, cancellationToken, request.ReturnRequestId);

        if (registration.Outcome.Refund is null)
            return new(registration.Outcome.ErrorCode ?? "payment.return_refund_unavailable", null);

        if (registration.IsNew)
            await refunds.ExecuteInitialAfterCommitAsync(registration, cancellationToken);

        return new(null, await FindAsync(request.ReturnRequestId, cancellationToken));
    }

    public async Task<ReturnRefundEvidence?> FindAsync(Guid returnRequestId,
        CancellationToken cancellationToken = default)
    {
        if (returnRequestId == Guid.Empty) return null;
        var refund = await db.Set<Refund>().AsNoTracking()
            .SingleOrDefaultAsync(item => item.ReturnRequestId == returnRequestId, cancellationToken);
        return refund is null ? null : ToEvidence(refund);
    }

    internal static ReturnRefundEvidence ToEvidence(Refund refund) => new(
        refund.Id.Value,
        refund.ReturnRequestId ?? Guid.Empty,
        refund.OrderId,
        refund.RecipientId,
        refund.Amount,
        refund.Currency,
        (refund.RequestedDestination ?? refund.Destination) == RefundDestination.Gateway ? "OriginalGateway" : "Wallet",
        refund.Destination == RefundDestination.Gateway ? "OriginalGateway" : "Wallet",
        refund.Status.ToString(),
        refund.Reference,
        refund.CompletedAt);

    private static bool SupportedCurrency(string value) => value.Trim().ToUpperInvariant() is "IRR" or "TOM";
}
