using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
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

    private static async Task<IResult> HandleAsync(ConfirmPaymentRequest request, IPaymentsDbContext db,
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

        // Gateways retry callbacks; a settled payment must answer the same way every time.
        if (transaction.IsSettled)
        {
            Record(db, request.Token, request, rawBody, "duplicate:already-settled", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", true));
        }

        var now = DateTimeOffset.UtcNow;
        if (!gateway.IsSuccessfulCallback(request.Status))
        {
            transaction.Fail(request.Status, now);
            Record(db, request.Token, request, rawBody, "failed:gateway-status", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "failed", false));
        }

        // The order may already be paid by an earlier transaction: this callback is a double payment.
        // The money is accepted and handed straight back to the wallet, so the customer is never charged twice.
        var order = await orderReader.GetAsync(transaction.OrderId, null, ct);
        if (order is { Status: "Paid" })
        {
            transaction.Succeed(request.Token, now);
            var overpayment = await refunds.RefundAsync(transaction.OrderId, transaction.Amount, RefundDestination.Wallet,
                "پرداخت تکراری؛ بازگشت خودکار", $"overpay:{transaction.Token}", ct);
            Record(db, request.Token, request, rawBody,
                overpayment.Succeeded ? "overpaid:refunded" : "overpaid:refund-failed", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", false, true));
        }

        var settled = await orders.MarkPaidAsync(transaction.OrderId, transaction.Amount, transaction.Token, ct);
        if (!settled)
        {
            Record(db, request.Token, request, rawBody, "rejected:order-not-payable", receivedAt);
            await db.SaveChangesAsync(ct);
            return Results.Problem("سفارش قابل تسویه نیست؛ با پشتیبانی تماس بگیرید.",
                statusCode: StatusCodes.Status409Conflict);
        }

        transaction.Succeed(request.Token, now);
        Record(db, request.Token, request, rawBody, "settled", receivedAt);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", false));
    }

    private static void Record(IPaymentsDbContext db, string token, ConfirmPaymentRequest request, string rawBody,
        string outcome, DateTimeOffset receivedAt) =>
        db.Set<GatewayCallback>().Add(GatewayCallback.Record(token, request.Status, request.Signature, rawBody, outcome,
            receivedAt));

}
