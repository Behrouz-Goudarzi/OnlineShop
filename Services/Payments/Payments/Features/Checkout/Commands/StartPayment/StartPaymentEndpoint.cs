using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineShop.Services.Payments.Domain.Channels;
using OnlineShop.Services.Payments.Domain.Channels.Enumerations;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Checkout.Commands.StartPayment;

internal sealed record StartPaymentRequest(Guid OrderId, Guid ChannelId);
internal sealed record StartPaymentResponse(Guid PaymentId, string RedirectUrl);

internal static class StartPaymentEndpoint
{
    internal static IEndpointRouteBuilder MapStartPaymentEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/payments/checkout", HandleAsync)
            .WithName("StartPayment")
            // A guest order has no owner, so its visitor must be able to pay it. The handler still
            // refuses to open a payment for any order that does belong to a customer.
            .AllowAnonymous();
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(StartPaymentRequest request, ClaimsPrincipal principal,
        IPaymentsDbContext db, IOrderPaymentReader orders, IPaymentGateway gateway,
        [FromServices] ILogger<PaymentTransaction> logger,
        CancellationToken ct)
    {
        var isBackOffice = principal.IsInRole("BackOffice") || principal.IsInRole("Admin");
        var customerId = Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed) ? parsed : (Guid?)null;

        var order = await orders.GetAsync(request.OrderId, isBackOffice ? null : customerId, ct);
        if (order is null) return Results.NotFound();
        // An anonymous caller may only pay an order that has no owner (guest checkout). Without this
        // check a null customer id would read as "no filter" and expose every order.
        if (!isBackOffice && customerId is null && order.CustomerId is not null) return Results.NotFound();
        if (!order.Payable)
            return Results.Problem("این سفارش در وضعیتی نیست که بتوان پرداخت کرد.", statusCode: StatusCodes.Status409Conflict);

        var channel = await db.Query<PaymentChannel>()
            .FirstOrDefaultAsync(item => item.Id == PaymentChannelId.From(request.ChannelId), ct);
        if (channel is null || !channel.IsActive)
            return Results.Problem("روش پرداخت انتخاب‌شده فعال نیست.", statusCode: StatusCodes.Status400BadRequest);
        if (channel.Kind != PaymentChannelKind.OnlineGateway)
            return Results.Problem("این روش پرداخت آنلاین نیست و از این مسیر قابل استفاده نیست.",
                statusCode: StatusCodes.Status400BadRequest);

        PaymentRedirect redirect;
        try
        {
            redirect = gateway.Start(order.Amount, order.Currency);
        }
        catch (PaymentGatewayUnavailableException exception)
        {
            logger.LogWarning(exception, "Payment gateway {Gateway} is unavailable for order {OrderId}.",
                gateway.Name, order.OrderId);
            return Results.Problem(
                title: "درگاه پرداخت موقتاً در دسترس نیست.",
                detail: "سفارش شما همچنان در انتظار پرداخت است. کمی بعد دوباره تلاش کنید.",
                statusCode: StatusCodes.Status503ServiceUnavailable,
                extensions: new Dictionary<string, object?> { ["code"] = "payment.gateway_unavailable" });
        }
        var transaction = PaymentTransaction.Create(order.OrderId, channel.Id, order.Amount, order.Currency,
            redirect.Token, DateTimeOffset.UtcNow);
        db.Set<PaymentTransaction>().Add(transaction);
        await db.SaveChangesAsync(ct);

        return Results.Ok(new StartPaymentResponse(transaction.Id.Value, redirect.RedirectUrl));
    }
}
