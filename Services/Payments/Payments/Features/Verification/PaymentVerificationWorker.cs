using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Payments.Features.Verification;

/// <summary>
/// A payment whose callback never arrives must not leave a paid order stuck. This job asks the
/// provider directly after <see cref="PaymentsOptions.VerifyAfterMinutes"/>, settles what the provider
/// confirms, requests a wallet refund for a double payment, and fails what was abandoned.
/// </summary>
internal sealed class PaymentVerificationWorker(IServiceScopeFactory scopes, IOptions<PaymentsOptions> options,
    ILogger<PaymentVerificationWorker> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await VerifyPendingAsync(scope.ServiceProvider, options.Value, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogWarning(exception, "Payment verification sweep failed; it will retry on the next tick.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Also called from the admin endpoint so support can force a sweep.</summary>
    internal static async Task<int> VerifyPendingAsync(IServiceProvider services, PaymentsOptions settings,
        CancellationToken cancellationToken)
    {
        var db = services.GetRequiredService<IPaymentsDbContext>();
        var gateway = services.GetRequiredService<IPaymentGateway>();
        var settler = services.GetRequiredService<IOrderPaymentSettler>();
        var reader = services.GetRequiredService<IOrderPaymentReader>();
        var refunds = services.GetRequiredService<RefundService>();

        var now = DateTimeOffset.UtcNow;
        var verifyBefore = now.AddMinutes(-settings.VerifyAfterMinutes);
        var abandonBefore = now.AddMinutes(-settings.AbandonAfterMinutes);

        var pending = await db.Set<PaymentTransaction>()
            .Where(transaction => transaction.Status == PaymentTransactionStatus.Pending
                && transaction.CreatedAt <= verifyBefore)
            .OrderBy(transaction => transaction.CreatedAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var touched = 0;
        foreach (var transaction in pending)
        {
            var verification = await gateway.VerifyAsync(transaction.Token, transaction.Amount, cancellationToken);
            if (!verification.Paid)
            {
                if (transaction.CreatedAt <= abandonBefore)
                {
                    transaction.Fail(verification.Error ?? "abandoned", now);
                    touched++;
                }
                continue;
            }

            var order = await reader.GetAsync(transaction.OrderId, null, cancellationToken);
            if (order is { Status: "Paid" })
            {
                transaction.Succeed(verification.Reference, now);
                await refunds.RefundAsync(transaction.OrderId, transaction.Amount, RefundDestination.Wallet,
                    "پرداخت تکراری؛ بازگشت خودکار", $"overpay:{transaction.Token}", cancellationToken);
                touched++;
                continue;
            }

            if (await settler.MarkPaidAsync(transaction.OrderId, transaction.Amount, transaction.Token, cancellationToken))
            {
                transaction.Succeed(verification.Reference, now);
                touched++;
            }
        }

        if (touched > 0) await db.SaveChangesAsync(cancellationToken);
        return touched;
    }
}
