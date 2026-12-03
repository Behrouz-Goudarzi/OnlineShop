using Microsoft.Extensions.Logging;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Refunds;

internal sealed record RefundCompletionResult(bool Succeeded, string? ErrorCode, string? Message);

/// <summary>Completes a wallet refund only after the wallet service confirms the exact credit.</summary>
internal sealed class RefundCompletionService(IPaymentRefundWallet wallets,
    IPaymentRefundCreditEvidenceReader walletEvidence, ILogger<RefundCompletionService> logger)
{
    internal const string Pending = "payment.refund_pending";

    internal async Task<RefundCompletionResult> CompleteAsync(Refund refund, Guid? customerId,
        GatewayRefund? gatewayResult, DateTimeOffset completedAt, CancellationToken cancellationToken)
    {
        if (refund.IsSucceeded) return new(true, null, null);
        if (refund.Status != RefundStatus.Requested)
            return new(false, Pending, "بازگشت وجه در وضعیت معلق است و نیاز به پیگیری دارد.");

        if (refund.Destination == RefundDestination.Gateway)
        {
            if (gatewayResult?.Status == GatewayRefundStatus.Succeeded)
            {
                refund.Complete(gatewayResult.Reference, completedAt);
                return new(true, null, null);
            }

            if (gatewayResult?.Status != GatewayRefundStatus.Declined)
            {
                refund.MarkPending("نتیجه بازپرداخت درگاه نامشخص است؛ پیش از هر تلاش دوباره تطبیق لازم است.");
                return new(false, Pending, "نتیجه بازپرداخت درگاه هنوز مشخص نیست.");
            }

            if (refund.ReturnRequestId is not null)
            {
                // A Returns-approved gateway destination is immutable. A decline is not permission to
                // send money to a different instrument or to treat the logical return as complete.
                refund.MarkPending("درگاه بازپرداخت را نپذیرفت؛ مقصد مصوب تغییر نمی‌کند و تطبیق لازم است.");
                return new(false, Pending, "درگاه بازپرداخت را نپذیرفت؛ مرجوعی تا تطبیق مسدود می‌ماند.");
            }

            // A fallback is allowed only for an explicit decline, never for an unknown outcome.
            refund.RouteToWalletFallback(gatewayResult.Error);
        }

        if (customerId is not { } ownerId || ownerId == Guid.Empty)
        {
            refund.MarkPending("سفارش صاحب کیف پول ندارد؛ بازپرداخت نیازمند پیگیری است.");
            return new(false, Pending, "برای این سفارش کیف پول مشتری در دسترس نیست.");
        }

        var key = $"refund:{refund.IdempotencyKey}";
        WalletMovement movement;
        PaymentRefundCreditEvidence? evidence;
        try
        {
            movement = await wallets.CreditAsync(refund.Id.Value, ownerId, refund.Amount, refund.Currency,
                "بازگشت وجه سفارش", key, key,
                cancellationToken);
            if (!movement.Succeeded)
            {
                refund.MarkPending("اعتبار کیف پول تأیید نشد؛ بازپرداخت نیازمند پیگیری است.");
                return new(false, Pending, "اعتبار کیف پول تأیید نشد؛ بازپرداخت در انتظار پیگیری است.");
            }

            evidence = await walletEvidence.FindAsync(refund.Id.Value, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Wallet refund credit outcome is unknown; refund remains pending.");
            refund.MarkPending("نتیجه اعتبار کیف پول نامشخص است؛ بازپرداخت نیازمند تطبیق است.");
            return new(false, Pending, "نتیجه اعتبار کیف پول مشخص نیست؛ بازپرداخت در انتظار پیگیری است.");
        }
        if (evidence is null || RefundWalletEvidenceEvaluator.Compare(refund, evidence).Status
            != RefundWalletEvidenceStatus.MatchingEvidence)
        {
            refund.MarkPending("انتساب اعتبار کیف پول به این بازپرداخت تأیید نشد؛ نیاز به تطبیق دارد.");
            return new(false, Pending, "انتساب اعتبار به این بازپرداخت تأیید نشد؛ بازپرداخت در انتظار تطبیق است.");
        }

        // This records when Payments observed the committed ledger evidence, not the wallet's commit time.
        refund.CompleteWalletCredit(RefundResultWriter.WalletMovementReference(evidence.WalletTransactionId),
            DateTimeOffset.UtcNow);
        return new(true, null, null);
    }
}
