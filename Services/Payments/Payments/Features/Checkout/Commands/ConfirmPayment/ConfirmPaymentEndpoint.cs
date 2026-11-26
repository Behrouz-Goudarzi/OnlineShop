using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Checkout.Commands.ConfirmPayment;

internal sealed record ConfirmPaymentRequest(string Token, string? Status, string? Signature);
internal sealed record ConfirmPaymentResponse(Guid OrderId, string Status, bool AlreadySettled);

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
        IOrderPaymentSettler orders, IPaymentGateway gateway, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return Results.Problem("توکن پرداخت ارسال نشده است.", statusCode: StatusCodes.Status400BadRequest);

        var transaction = await db.Set<PaymentTransaction>()
            .FirstOrDefaultAsync(item => item.Token == request.Token, ct);
        if (transaction is null) return Results.NotFound();

        if (!gateway.VerifySignature(request.Token, request.Signature))
            return Results.Problem("امضای بازگشت پرداخت معتبر نیست.", statusCode: StatusCodes.Status400BadRequest);

        // Gateways retry callbacks; a settled payment must answer the same way every time.
        if (transaction.IsSettled)
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", true));

        var now = DateTimeOffset.UtcNow;
        if (!gateway.IsSuccessfulCallback(request.Status))
        {
            transaction.Fail(request.Status, now);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "failed", false));
        }

        var settled = await orders.MarkPaidAsync(transaction.OrderId, transaction.Amount, transaction.Token, ct);
        if (!settled)
            return Results.Problem("سفارش قابل تسویه نیست؛ با پشتیبانی تماس بگیرید.",
                statusCode: StatusCodes.Status409Conflict);

        transaction.Succeed(request.Token, now);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ConfirmPaymentResponse(transaction.OrderId, "paid", false));
    }
}
