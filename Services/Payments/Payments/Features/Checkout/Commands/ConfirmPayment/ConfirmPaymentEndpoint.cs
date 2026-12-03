using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Checkout.Commands.ConfirmPayment;

internal sealed record ConfirmPaymentRequest(string Token, string? Status, string? Signature);
internal sealed record ConfirmPaymentResponse(Guid OrderId, string Status, bool AlreadySettled, bool Overpaid = false);

internal static class ConfirmPaymentEndpoint
{
    internal static IEndpointRouteBuilder MapConfirmPaymentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        // The gateway returns the buyer to this endpoint, so it cannot require a bearer token.
        endpoints.MapPost("/api/payments/callback", HandleAsync)
            .WithName("ConfirmPayment")
            .AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(ConfirmPaymentRequest request, PaymentsDbContext db,
        IOrderPaymentSettler orders, IOrderPaymentReader orderReader, IPaymentGateway gateway, RefundService refunds,
        CancellationToken ct)
    {
        // The payload as received, kept for the audit trail. It carries the gateway token and the
        // signature value only; no key or card data ever reaches this endpoint.
        var rawBody = System.Text.Json.JsonSerializer.Serialize(request);
        var receivedAt = DateTimeOffset.UtcNow;

        if (string.IsNullOrWhiteSpace(request.Token))
        {
            Record(db, string.Empty, request, rawBody, "rejected:missing-token", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Problem("توکن پرداخت ارسال نشده است.", statusCode: StatusCodes.Status400BadRequest);
        }

        var transaction = await db.Set<PaymentTransaction>()
            .FirstOrDefaultAsync(item => item.Token == request.Token, ct);
        if (transaction is null)
        {
            Record(db, request.Token, request, rawBody, "rejected:unknown-token", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.NotFound();
        }

        if (!gateway.VerifySignature(request.Token, request.Signature))
        {
            Record(db, request.Token, request, rawBody, "rejected:bad-signature", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Problem("امضای بازگشت پرداخت معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);
        }

        var now = DateTimeOffset.UtcNow;
        // A callback that reports a failure settles nothing: it only records the refused attempt, so it
        // needs neither the settlement lock nor a transaction of its own.
        if (!gateway.IsSuccessfulCallback(request.Status))
        {
            transaction.Fail(request.Status, now);
            Record(db, request.Token, request, rawBody, "failed:gateway-status", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "failed", false));
        }

        // D-15: a gateway retries a callback, and a buyer double-clicks "pay", so several callbacks for
        // one order can arrive in the same instant. Settlement is serialized per order with a
        // transaction-scoped application lock and the payment is re-read under that lock, so the
        // callbacks that waited answer "already settled" instead of releasing stock, issuing an
        // invoice and posting a sale a second time.
        await using var settlement = await db.Database.BeginTransactionAsync(ct);
        await AcquireOrderLockAsync(db, transaction.OrderId, ct);

        var current = await db.Query<PaymentTransaction>()
            .FirstOrDefaultAsync(item => item.Id == transaction.Id, ct);
        if (current is null || current.Status != PaymentTransactionStatus.Pending)
        {
            Record(db, request.Token, request, rawBody, "duplicate:already-settled", receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId,
                current?.Status == PaymentTransactionStatus.Succeeded ? "paid" : "failed", true));
        }

        // The order may already be paid by an earlier transaction: this callback is a double payment.
        // The second payment and its refund obligation must commit together. Financial execution is
        // deliberately deferred until after that commit succeeds.
        var order = await orderReader.GetAsync(transaction.OrderId, null, ct);
        if (order is { Status: "Paid" })
        {
            transaction.Succeed(request.Token, now);
            // Make the second successful payment visible to the cap query inside this same transaction.
            await db.SaveChangesAsync(ct);
            var registration = await refunds.RegisterAsync(transaction.OrderId, transaction.Amount,
                RefundDestination.Wallet, transaction.Currency, "پرداخت تکراری؛ بازگشت خودکار", $"overpay:{transaction.Token}",
                order.CustomerId, transaction.Id.Value, ct);
            Record(db, request.Token, request, rawBody,
                registration.Outcome.Refund is null ? "overpaid:refund-not-registered" : "overpaid:refund-requested",
                receivedAt);
            await db.SaveChangesAsync(ct);
            await settlement.CommitAsync(ct);

            // The one-use execution claim exists only on a newly inserted row. Replays and conflicts are read-only.
            if (registration.IsNew)
                await refunds.ExecuteInitialAfterCommitAsync(registration, ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", false, true));
        }

        var settled = await orders.MarkPaidAsync(transaction.OrderId, transaction.Amount, transaction.Currency,
            transaction.Token, ct);
        if (!settled)
        {
            Record(db, request.Token, request, rawBody, "rejected:order-not-payable", receivedAt);
            await db.SaveChangesAsync(ct);
            // The audit row is kept even when the answer is a refusal.
            await settlement.CommitAsync(ct);
            return Results.Problem("سفارش قابل تسویه نیست؛ با پشتیبانی تماس بگیرید.",
                statusCode: StatusCodes.Status409Conflict);
        }

        transaction.Succeed(request.Token, now);
        Record(db, request.Token, request, rawBody, "settled", receivedAt);
        await db.SaveChangesAsync(ct);
        await settlement.CommitAsync(ct);
        return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", false));
    }

    /// <summary>
    /// Serializes the settlement of one order. <c>sp_getapplock</c> holds the lock for the lifetime of
    /// the surrounding transaction, so the payment row, the gateway callback row and everything the
    /// settlement triggers elsewhere are written as one unit, and a duplicate callback can never
    /// interleave with the one that is settling.
    /// </summary>
    private static async Task AcquireOrderLockAsync(PaymentsDbContext db, Guid orderId, CancellationToken cancellationToken)
    {
        var resource = $"payments.settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the settlement lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }

    private static void Record(IPaymentsDbContext db, string token, ConfirmPaymentRequest request, string rawBody,
        string outcome, DateTimeOffset receivedAt) =>
        db.Set<GatewayCallback>().Add(GatewayCallback.Record(token, request.Status, request.Signature, rawBody, outcome,
            receivedAt));

}
