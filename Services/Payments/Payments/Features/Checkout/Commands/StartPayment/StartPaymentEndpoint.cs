using System.Security.Claims;
using Microsoft.Data.SqlClient;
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
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Payments.Features.Checkout.Commands.StartPayment;

internal sealed record StartPaymentRequest(Guid OrderId, Guid ChannelId);
internal sealed record StartPaymentResponse(Guid PaymentId, string? RedirectUrl, string Status);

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

    private static async Task<IResult> HandleAsync(StartPaymentRequest request, HttpRequest httpRequest, ClaimsPrincipal principal,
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

        var keyValues = httpRequest.Headers["Idempotency-Key"];
        var hasKeyHeader = keyValues.Count > 0;
        if (hasKeyHeader && (keyValues.Count != 1 || string.IsNullOrWhiteSpace(keyValues[0])
            || keyValues[0]!.Length > 128)) return InvalidIdempotencyKey();
        var idempotencyKey = hasKeyHeader ? keyValues[0]!.Trim() : null;

        decimal gatewayAmount = 0m;
        if (order.Currency is "IRR" or "TOM")
        {
            try
            {
                gatewayAmount = order.Currency switch
                {
                    Currency.IranToman => Money.FromToman(order.Amount).ToRial().Amount,
                    Currency.IranRial => order.Amount,
                    _ => 0m
                };
            }
            catch (OverflowException) { }
        }

        if (idempotencyKey is not null)
        {
            var keyedAttempt = await db.Query<PaymentStartAttempt>().FirstOrDefaultAsync(attempt =>
                attempt.OrderId == order.OrderId && attempt.IdempotencyKey == idempotencyKey, ct);
            if (keyedAttempt is not null)
                return await KeyedAttemptResultAsync(db, keyedAttempt, request.ChannelId, gatewayAmount, ct);
        }

        if (!order.Payable)
            return Results.Problem("این سفارش در وضعیتی نیست که بتوان پرداخت کرد.", statusCode: StatusCodes.Status409Conflict);
        if (order.Currency is not ("IRR" or "TOM"))
            return Results.Problem(title: "واحد پول سفارش پشتیبانی نمی‌شود.",
                detail: "پیش از آغاز پرداخت، واحد پول سفارش باید بررسی شود.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "payment.currency_unsupported" });

        // PaymentTransactions.Amount is decimal(18,2). Do not round or call a PSP with a value
        // that the persisted transaction cannot represent exactly.
        if (gatewayAmount <= 0 || gatewayAmount > 9_999_999_999_999_999.99m
            || decimal.Round(gatewayAmount, 2, MidpointRounding.AwayFromZero) != gatewayAmount)
            return Results.Problem(title: "مبلغ سفارش برای پرداخت قابل ثبت نیست.",
                detail: "مبلغ یا دقت آن از ظرفیت ثبت پرداخت بیشتر است.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "payment.amount_out_of_range" });

        var channel = await db.Query<PaymentChannel>()
            .FirstOrDefaultAsync(item => item.Id == PaymentChannelId.From(request.ChannelId), ct);
        if (channel is null)
            return Results.Problem("روش پرداخت انتخاب‌شده فعال نیست.", statusCode: StatusCodes.Status400BadRequest);
        if (channel.Kind != PaymentChannelKind.OnlineGateway)
            return Results.Problem("این روش پرداخت آنلاین نیست و از این مسیر قابل استفاده نیست.",
                statusCode: StatusCodes.Status400BadRequest);

        var existingAttempt = await FindActiveAttemptAsync(db, order.OrderId, ct);
        if (existingAttempt is not null)
        {
            if (idempotencyKey is not null && !string.Equals(existingAttempt.IdempotencyKey, idempotencyKey, StringComparison.Ordinal))
                return PaymentInProgress();
            return await ExistingAttemptResultAsync(db, existingAttempt, request.ChannelId, gatewayAmount, ct);
        }

        // Rows written before start attempts existed cannot safely be retried: their PSP start may
        // have been accepted even though the local result was lost.
        var legacyPending = await db.Query<PaymentTransaction>().AnyAsync(transaction =>
            transaction.OrderId == order.OrderId && transaction.Status == PaymentTransactionStatus.Pending, ct);
        if (legacyPending) return StartUnderReview();

        if (channel.UsesSepProvider)
            return Results.Problem(title: "SEP payment channel is not ready.",
                detail: "SEP configuration and verification are incomplete.",
                statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "payment.channel_not_ready" });

        if (!channel.IsActive)
            return Results.Problem("روش پرداخت انتخاب‌شده فعال نیست.", statusCode: StatusCodes.Status400BadRequest);

        var attempt = PaymentStartAttempt.Create(Guid.NewGuid(), order.OrderId, channel.Id.Value,
            gatewayAmount, Currency.IranRial, DateTimeOffset.UtcNow, idempotencyKey);
        db.Set<PaymentStartAttempt>().Add(attempt);
        try
        {
            // SaveChanges commits the exclusive order claim before any network call. The filtered
            // unique index is the cross-instance arbiter; there is no SQL transaction held open below.
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            if (idempotencyKey is not null)
            {
                var keyedWinner = await db.Query<PaymentStartAttempt>().FirstOrDefaultAsync(item =>
                    item.OrderId == order.OrderId && item.IdempotencyKey == idempotencyKey, ct);
                if (keyedWinner is not null)
                    return await KeyedAttemptResultAsync(db, keyedWinner, request.ChannelId, gatewayAmount, ct);
            }
            var winner = await FindActiveAttemptAsync(db, order.OrderId, ct);
            if (winner is null) throw;
            if (idempotencyKey is not null && !string.Equals(winner.IdempotencyKey, idempotencyKey, StringComparison.Ordinal))
                return PaymentInProgress();
            return await ExistingAttemptResultAsync(db, winner, request.ChannelId, gatewayAmount, ct);
        }

        PaymentRedirect redirect;
        try
        {
            redirect = gateway.Start(gatewayAmount, Currency.IranRial);
        }
        catch (PaymentGatewayStartRejectedException)
        {
            attempt.MarkRejected();
            try
            {
                await db.SaveChangesAsync(CancellationToken.None);
                return Results.Problem(title: "درگاه درخواست شروع پرداخت را نپذیرفت.",
                    detail: "سفارش شما همچنان در انتظار پرداخت است.",
                    statusCode: StatusCodes.Status409Conflict,
                    extensions: new Dictionary<string, object?> { ["code"] = "payment.gateway_start_rejected" });
            }
            catch (Exception)
            {
                logger.LogWarning("Could not persist a definitive gateway rejection for order {OrderId}.", order.OrderId);
                return StartUnderReview();
            }
        }

        catch (Exception)
        {
            // A transport failure can happen after the PSP accepted the request. Persist the
            // conservative state best-effort; the already-committed InProgress row blocks retries
            // even if this second write also fails.
            attempt.MarkOutcomeUnknown();
            try
            {
                await db.SaveChangesAsync(CancellationToken.None);
            }
            catch (Exception)
            {
                logger.LogWarning("Could not persist the unknown start outcome for order {OrderId}.", order.OrderId);
            }
            logger.LogWarning("Payment start outcome is unknown for order {OrderId}.", order.OrderId);
            return StartUnderReview();
        }

        try
        {
            attempt.MarkStarted(redirect.Token, redirect.RedirectUrl);
            var transaction = PaymentTransaction.Create(attempt.Id, order.OrderId, channel.Id, gatewayAmount,
                Currency.IranRial, redirect.Token, DateTimeOffset.UtcNow);
            db.Set<PaymentTransaction>().Add(transaction);
            // Store the reusable redirect and callback transaction atomically. If commit outcome is
            // unclear, a fresh request will either replay Started or remain blocked by InProgress.
            await db.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            logger.LogWarning("Could not persist the gateway start result for order {OrderId}.", order.OrderId);
            return StartUnderReview();
        }

        return Results.Ok(new StartPaymentResponse(attempt.Id, redirect.RedirectUrl, "started"));
    }

    private static async Task<PaymentStartAttempt?> FindActiveAttemptAsync(IPaymentsDbContext db, Guid orderId,
        CancellationToken ct) => await db.Query<PaymentStartAttempt>().FirstOrDefaultAsync(attempt =>
        attempt.OrderId == orderId && (attempt.Status == PaymentStartAttemptStatus.InProgress
            || attempt.Status == PaymentStartAttemptStatus.OutcomeUnknown
            || attempt.Status == PaymentStartAttemptStatus.Started), ct);

    private static async Task<IResult> ExistingAttemptResultAsync(IPaymentsDbContext db,
        PaymentStartAttempt attempt, Guid channelId, decimal amount, CancellationToken ct)
    {
        if (!attempt.Matches(channelId, amount, Currency.IranRial)) return AttemptConflict();
        if (attempt.Status != PaymentStartAttemptStatus.Started
            || string.IsNullOrWhiteSpace(attempt.GatewayToken)
            || string.IsNullOrWhiteSpace(attempt.RedirectUrl))
            return StartUnderReview();

        var payment = await db.Query<PaymentTransaction>()
            .FirstOrDefaultAsync(transaction => transaction.Id == PaymentTransactionId.From(attempt.Id), ct);
        if (payment is null || payment.Status != PaymentTransactionStatus.Pending
            || !string.Equals(payment.Token, attempt.GatewayToken, StringComparison.Ordinal))
            return StartUnderReview();

        return Results.Ok(new StartPaymentResponse(attempt.Id, attempt.RedirectUrl, "started"));
    }

    private static async Task<IResult> KeyedAttemptResultAsync(IPaymentsDbContext db, PaymentStartAttempt attempt,
        Guid channelId, decimal amount, CancellationToken ct)
    {
        if (!attempt.Matches(channelId, amount, Currency.IranRial)) return AttemptConflict();
        if (attempt.Status == PaymentStartAttemptStatus.Rejected)
            return Results.Problem(title: "درگاه درخواست شروع پرداخت را نپذیرفت.",
                detail: "سفارش شما همچنان در انتظار پرداخت است.", statusCode: StatusCodes.Status409Conflict,
                extensions: new Dictionary<string, object?> { ["code"] = "payment.gateway_start_rejected" });
        if (attempt.Status is PaymentStartAttemptStatus.InProgress or PaymentStartAttemptStatus.OutcomeUnknown)
            return StartUnderReview();
        if (attempt.Status == PaymentStartAttemptStatus.Completed)
        {
            var completed = await db.Query<PaymentTransaction>().FirstOrDefaultAsync(
                item => item.Id == PaymentTransactionId.From(attempt.Id), ct);
            if (completed is null || completed.Status == PaymentTransactionStatus.Pending) return StartUnderReview();
            if (completed.Status == PaymentTransactionStatus.Succeeded)
                return Results.Ok(new StartPaymentResponse(attempt.Id, null, "paid"));
            if (completed.Status == PaymentTransactionStatus.Failed)
                return Results.Ok(new StartPaymentResponse(attempt.Id, null, "failed"));
            return StartUnderReview();
        }
        return await ExistingAttemptResultAsync(db, attempt, channelId, amount, ct);
    }

    private static IResult StartUnderReview() => Results.Problem(
        title: "نتیجهٔ شروع پرداخت در حال بررسی است.",
        detail: "درخواست پرداخت تازه‌ای ارسال نشده است. برای پیگیری سفارش از صفحهٔ سفارش‌ها استفاده کنید.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "payment.start_under_review" });

    private static IResult AttemptConflict() => Results.Problem(
        title: "برای این سفارش تلاش پرداخت دیگری ثبت شده است.",
        detail: "مشخصات درخواست با تلاش ثبت‌شده تطبیق ندارد.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "payment.start_attempt_conflict" });

    private static IResult PaymentInProgress() => Results.Problem(
        title: "برای این سفارش تلاش پرداخت دیگری در حال انجام است.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "PAYMENT_IN_PROGRESS" });

    private static IResult InvalidIdempotencyKey() => Results.Problem(
        title: "کلید جلوگیری از تکرار درخواست معتبر نیست.", statusCode: StatusCodes.Status400BadRequest,
        extensions: new Dictionary<string, object?> { ["code"] = "payment.idempotency_key_invalid" });

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.GetBaseException() is SqlException { Number: 2601 or 2627 };
}
