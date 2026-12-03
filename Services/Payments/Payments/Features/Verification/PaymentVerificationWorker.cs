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
        var db = services.GetRequiredService<PaymentsDbContext>();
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
                // The second successful payment and its Requested refund obligation must commit
                // together. The wallet is called only after that caller-owned transaction commits.
                await using var settlement = await db.Database.BeginTransactionAsync(cancellationToken);
                await AcquireOrderLockAsync(db, transaction.OrderId, cancellationToken);
                var current = await db.Set<PaymentTransaction>()
                    .FirstOrDefaultAsync(item => item.Id == transaction.Id, cancellationToken);
                if (current is null || current.Status != PaymentTransactionStatus.Pending)
                {
                    await settlement.RollbackAsync(cancellationToken);
                    continue;
                }

                var currentOrder = await reader.GetAsync(current.OrderId, null, cancellationToken);
                if (currentOrder is not { Status: "Paid" })
                {
                    await settlement.RollbackAsync(cancellationToken);
                    continue;
                }

                current.Succeed(verification.Reference, now);
                await db.SaveChangesAsync(cancellationToken);
                var registration = await refunds.RegisterAsync(current.OrderId, current.Amount,
                    RefundDestination.Wallet, current.Currency, "پرداخت تکراری؛ بازگشت خودکار",
                    $"overpay:{current.Token}", currentOrder.CustomerId, current.Id.Value, cancellationToken);
                var auditOutcome = registration.Outcome.Refund is null
                    ? "verified:overpaid:refund-not-registered"
                    : registration.IsNew
                        ? "verified:overpaid:refund-requested"
                        : "verified:overpaid:refund-existing";
                db.Set<GatewayCallback>().Add(GatewayCallback.Record(current.Token, "verified", null,
                    "{\"source\":\"payment-verification-worker\"}", auditOutcome, now));
                await db.SaveChangesAsync(cancellationToken);
                await settlement.CommitAsync(cancellationToken);

                if (registration.IsNew)
                    await refunds.ExecuteInitialAfterCommitAsync(registration, cancellationToken);
                touched++;
                continue;
            }

            if (await settler.MarkPaidAsync(transaction.OrderId, transaction.Amount, transaction.Currency,
                    transaction.Token, cancellationToken))
            {
                transaction.Succeed(verification.Reference, now);
                touched++;
            }
        }

        if (touched > 0) await db.SaveChangesAsync(cancellationToken);
        return touched;
    }

    private static async Task AcquireOrderLockAsync(PaymentsDbContext db, Guid orderId,
        CancellationToken cancellationToken)
    {
        var resource = $"payments.settle.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the verification settlement lock (code ', @result, N').');
                THROW 51000, @message, 1;
            END
            """, cancellationToken);
    }
}
