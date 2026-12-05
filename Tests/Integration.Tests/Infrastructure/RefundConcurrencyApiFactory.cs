using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Persistence;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Integration.Tests.Infrastructure;

internal sealed class RefundConcurrencyControl
{
    private string? _secondRequestMarker;
    private TaskCompletionSource _secondRequestArrived = NewSignal();
    private readonly TaskCompletionSource _walletEntered = NewSignal();
    private readonly TaskCompletionSource _releaseWallet = NewSignal();
    private TaskCompletionSource _walletCommitted = NewSignal();
    private TaskCompletionSource _releaseAfterWalletCommit = NewSignal();
    private readonly TaskCompletionSource _gatewayEntered = NewSignal();
    private readonly TaskCompletionSource _releaseGateway = NewSignal();
    private readonly TaskCompletionSource _verificationEntered = NewSignal();
    private readonly TaskCompletionSource _releaseVerification = NewSignal();
    private int _walletRefundCalls;
    private int _gatewayRefundCalls;
    private GatewayRefundCall? _gatewayRefundAtEntry;
    private RefundIntentSnapshot? _walletIntentAtEntry;
    private RefundIntentSnapshot? _gatewayIntentAtEntry;
    private int _walletOutcomeUnknown;
    private int _gatewayOutcomeOverride;
    private string? _gatewaySuccessReferenceOverride;
    private int _ignoreGatewayCancellation;
    private int _holdVerification;
    private int _holdAfterWalletCommit;
    private readonly ConcurrentQueue<RefundResultWriteStatus> _refundResultWrites = new();

    public int WalletRefundCalls => Volatile.Read(ref _walletRefundCalls);
    public int GatewayRefundCalls => Volatile.Read(ref _gatewayRefundCalls);
    public GatewayRefundCall? GatewayRefundAtEntry => Volatile.Read(ref _gatewayRefundAtEntry);
    public RefundIntentSnapshot? WalletIntentAtEntry => Volatile.Read(ref _walletIntentAtEntry);
    public RefundIntentSnapshot? GatewayIntentAtEntry => Volatile.Read(ref _gatewayIntentAtEntry);
    public Task WalletEntered => _walletEntered.Task;
    public Task WalletCommitted => Volatile.Read(ref _walletCommitted).Task;
    public Task GatewayEntered => _gatewayEntered.Task;
    public Task VerificationEntered => _verificationEntered.Task;
    public Task SecondRequestArrived => Volatile.Read(ref _secondRequestArrived).Task;

    public void ExpectSecondRequest(string marker)
    {
        Volatile.Write(ref _secondRequestArrived, NewSignal());
        Volatile.Write(ref _secondRequestMarker, marker);
    }

    public void SignalRequest(string? marker)
    {
        if (marker is not null && string.Equals(marker, Volatile.Read(ref _secondRequestMarker), StringComparison.Ordinal))
            Volatile.Read(ref _secondRequestArrived).TrySetResult();
    }

    public async Task EnterWalletRefundAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _walletRefundCalls) == 1) _walletEntered.TrySetResult();
        await _releaseWallet.Task.WaitAsync(cancellationToken);
    }

    public async Task EnterGatewayRefundAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Increment(ref _gatewayRefundCalls) == 1) _gatewayEntered.TrySetResult();
        if (Volatile.Read(ref _ignoreGatewayCancellation) == 1)
            await _releaseGateway.Task;
        else
            await _releaseGateway.Task.WaitAsync(cancellationToken);
    }

    public void RecordGatewayRefund(string token, decimal amount) =>
        Volatile.Write(ref _gatewayRefundAtEntry, new GatewayRefundCall(token, amount));


    public void ReleaseWallet() => _releaseWallet.TrySetResult();
    public void HoldAfterWalletCommit()
    {
        Volatile.Write(ref _walletCommitted, NewSignal());
        Volatile.Write(ref _releaseAfterWalletCommit, NewSignal());
        Volatile.Write(ref _holdAfterWalletCommit, 1);
    }
    public async Task PauseAfterWalletCommitAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _holdAfterWalletCommit, 0) != 1) return;
        Volatile.Read(ref _walletCommitted).TrySetResult();
        await Volatile.Read(ref _releaseAfterWalletCommit).Task.WaitAsync(cancellationToken);
    }
    public void ReleaseAfterWalletCommit() => Volatile.Read(ref _releaseAfterWalletCommit).TrySetResult();
    public void RecordRefundResultWrite(RefundResultWriteStatus status) => _refundResultWrites.Enqueue(status);
    public IReadOnlyList<RefundResultWriteStatus> RefundResultWrites => _refundResultWrites.ToArray();
    public void ReleaseGateway() => _releaseGateway.TrySetResult();
    public void HoldVerification() => Volatile.Write(ref _holdVerification, 1);
    public void ReleaseVerification() => _releaseVerification.TrySetResult();
    public void MakeWalletOutcomeUnknown() => Volatile.Write(ref _walletOutcomeUnknown, 1);
    public bool ConsumeWalletOutcomeUnknown() => Interlocked.Exchange(ref _walletOutcomeUnknown, 0) == 1;
    public void MakeGatewayOutcomeUnknown() => Volatile.Write(ref _gatewayOutcomeOverride, 2);
    public void MakeGatewayOutcomeDeclined() => Volatile.Write(ref _gatewayOutcomeOverride, 1);
    public void MakeGatewayOutcomeSucceeded(string? reference)
    {
        Volatile.Write(ref _gatewaySuccessReferenceOverride, reference);
        Volatile.Write(ref _gatewayOutcomeOverride, 3);
    }
    public void IgnoreGatewayCancellation() => Volatile.Write(ref _ignoreGatewayCancellation, 1);
    public GatewayRefund? ConsumeGatewayOutcomeOverride() => Interlocked.Exchange(ref _gatewayOutcomeOverride, 0) switch
    {
        1 => GatewayRefund.Declined("Test gateway conclusively declined the refund."),
        2 => GatewayRefund.Unknown("Test gateway outcome is unknown."),
        3 => GatewayRefund.Success(Volatile.Read(ref _gatewaySuccessReferenceOverride)),
        _ => null
    };

    public async Task WaitAtVerificationAsync(CancellationToken cancellationToken)
    {
        if (Volatile.Read(ref _holdVerification) == 0) return;
        _verificationEntered.TrySetResult();
        await _releaseVerification.Task.WaitAsync(cancellationToken);
    }

    public async Task CaptureWalletIntentAsync(IServiceScopeFactory scopes, string key)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var refund = await db.Set<Refund>().AsNoTracking().SingleOrDefaultAsync(item => item.IdempotencyKey == key);
        if (refund is null) return;
        var sourcePaymentStatus = refund.PaymentTransactionId is { } paymentId
            ? await db.Set<PaymentTransaction>().AsNoTracking().Where(item => item.Id == PaymentTransactionId.From(paymentId))
                .Select(item => (PaymentTransactionStatus?)item.Status).SingleOrDefaultAsync()
            : null;
        var callbackOutcome = await db.Set<GatewayCallback>().AsNoTracking()
            .Where(item => item.Token == key.Replace("overpay:", string.Empty, StringComparison.Ordinal))
            .OrderByDescending(item => item.ReceivedAt)
            .Select(item => item.Outcome)
            .FirstOrDefaultAsync();
        Volatile.Write(ref _walletIntentAtEntry, Snapshot(refund, callbackOutcome, sourcePaymentStatus));
    }

    public async Task CaptureGatewayIntentAsync(IServiceScopeFactory scopes, string paymentToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var payment = await db.Set<PaymentTransaction>().AsNoTracking()
            .SingleOrDefaultAsync(item => item.Token == paymentToken);
        if (payment is null) return;
        var refund = await db.Set<Refund>().AsNoTracking()
            .Where(item => item.PaymentTransactionId == payment.Id.Value && item.Status == RefundStatus.Requested)
            .OrderByDescending(item => item.CreatedAt)
            .FirstOrDefaultAsync();
        if (refund is null) return;
        Volatile.Write(ref _gatewayIntentAtEntry, Snapshot(refund, null, payment.Status));
    }

    private static RefundIntentSnapshot Snapshot(Refund refund, string? callbackOutcome,
        PaymentTransactionStatus? sourcePaymentStatus) => new(refund.Id.Value,
        refund.OrderId, refund.PaymentTransactionId, refund.Amount, refund.Currency, refund.RecipientId,
        refund.RequestedDestination, refund.Status, refund.CompletedAt, callbackOutcome, sourcePaymentStatus);

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);
}

internal sealed record RefundIntentSnapshot(Guid RefundId, Guid OrderId, Guid? PaymentTransactionId, decimal Amount,
    string Currency, Guid? RecipientId, RefundDestination? RequestedDestination, RefundStatus Status,
    DateTimeOffset? CompletedAt, string? CallbackOutcome, PaymentTransactionStatus? SourcePaymentStatus);

internal sealed record GatewayRefundCall(string Token, decimal Amount);

internal sealed class RefundConcurrencyApiFactory(RefundConcurrencyControl control,
    bool disablePaymentVerificationWorker = false) : TestApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            if (disablePaymentVerificationWorker)
            {
                var worker = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationType == typeof(PaymentVerificationWorker));
                if (worker is not null) services.Remove(worker);
            }

            services.AddSingleton(control);
            services.AddSingleton<IStartupFilter>(new RefundRequestSignalStartupFilter(control));

            var walletRegistration = services.Last(descriptor => descriptor.ServiceType == typeof(IWalletService));
            services.RemoveAll<IWalletService>();
            services.AddScoped<IWalletService>(provider => new CoordinatedWalletService(
                (IWalletService)CreateRegisteredService(walletRegistration, provider), control,
                provider.GetRequiredService<IServiceScopeFactory>()));

            var refundWalletRegistration = services.Last(descriptor => descriptor.ServiceType == typeof(IPaymentRefundWallet));
            services.RemoveAll<IPaymentRefundWallet>();
            services.AddScoped<IPaymentRefundWallet>(provider => new CoordinatedPaymentRefundWallet(
                (IPaymentRefundWallet)CreateRegisteredService(refundWalletRegistration, provider), control,
                provider.GetRequiredService<IServiceScopeFactory>()));

            var resultWriterRegistration = services.Last(descriptor => descriptor.ServiceType == typeof(IRefundResultWriter));
            services.RemoveAll<IRefundResultWriter>();
            services.AddScoped<IRefundResultWriter>(provider => new RecordingRefundResultWriter(
                (IRefundResultWriter)CreateRegisteredService(resultWriterRegistration, provider), control));

            var gatewayRegistration = services.Last(descriptor => descriptor.ServiceType == typeof(IPaymentGateway));
            services.RemoveAll<IPaymentGateway>();
            services.AddSingleton<IPaymentGateway>(provider => new CountingPaymentGateway(
                (IPaymentGateway)CreateRegisteredService(gatewayRegistration, provider), control,
                provider.GetRequiredService<IServiceScopeFactory>()));
        });
    }

    private static object CreateRegisteredService(ServiceDescriptor descriptor, IServiceProvider provider) =>
        descriptor.ImplementationFactory?.Invoke(provider)
        ?? (descriptor.ImplementationType is { } implementationType
            ? ActivatorUtilities.CreateInstance(provider, implementationType)
            : descriptor.ImplementationInstance
              ?? throw new InvalidOperationException($"No implementation registered for {descriptor.ServiceType}."));
}

internal sealed class CoordinatedPaymentRefundWallet(IPaymentRefundWallet inner, RefundConcurrencyControl control,
    IServiceScopeFactory scopes) : IPaymentRefundWallet
{
    public async Task<WalletMovement> CreditAsync(Guid paymentRefundId, Guid userId, decimal refundAmount,
        string refundCurrency, string reason, string reference, string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var key = idempotencyKey.StartsWith("refund:", StringComparison.Ordinal)
            ? idempotencyKey["refund:".Length..]
            : idempotencyKey;
        await control.CaptureWalletIntentAsync(scopes, key);
        await control.EnterWalletRefundAsync(cancellationToken);
        if (control.ConsumeWalletOutcomeUnknown())
            throw new InvalidOperationException("Test double simulates an unresolved wallet outcome.");
        var movement = await inner.CreditAsync(paymentRefundId, userId, refundAmount, refundCurrency,
            reason, reference, idempotencyKey, cancellationToken);
        await control.PauseAfterWalletCommitAsync(cancellationToken);
        return movement;
    }

    public Task<PaymentRefundCreditEvidence?> FindAsync(Guid paymentRefundId,
        CancellationToken cancellationToken = default) => inner.FindAsync(paymentRefundId, cancellationToken);
}

internal sealed class RecordingRefundResultWriter(IRefundResultWriter inner, RefundConcurrencyControl control)
    : IRefundResultWriter
{
    public async Task<RefundResultWriteOutcome> RecordInitialWalletResultAsync(Refund committedIntent, Refund result,
        RefundDestination expectedPersistedDestination, CancellationToken cancellationToken = default)
    {
        var outcome = await inner.RecordInitialWalletResultAsync(committedIntent, result,
            expectedPersistedDestination, cancellationToken);
        control.RecordRefundResultWrite(outcome.Status);
        return outcome;
    }

    public async Task<RefundResultWriteOutcome> RecordWalletEvidenceAsync(Guid refundId, DateTimeOffset detectedAt,
        CancellationToken cancellationToken = default)
    {
        var outcome = await inner.RecordWalletEvidenceAsync(refundId, detectedAt, cancellationToken);
        control.RecordRefundResultWrite(outcome.Status);
        return outcome;
    }
}

internal sealed class RefundRequestSignalStartupFilter(RefundConcurrencyControl control) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            if (HttpMethods.IsPost(context.Request.Method)
                && (context.Request.Path.Equals("/api/payments/refunds", StringComparison.OrdinalIgnoreCase)
                    || (context.Request.Path.StartsWithSegments("/api/admin/returns")
                        && (context.Request.Path.Value?.EndsWith("/refund", StringComparison.OrdinalIgnoreCase) == true
                            || context.Request.Path.Value?.EndsWith("/request-refund", StringComparison.OrdinalIgnoreCase) == true))))
                control.SignalRequest(context.Request.Headers["X-Refund-Test-Request"].FirstOrDefault());
            await nextMiddleware();
        });
        next(app);
    };
}

internal sealed class CoordinatedWalletService(IWalletService inner, RefundConcurrencyControl control,
    IServiceScopeFactory scopes) : IWalletService
{
    public Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        inner.CreditAsync(userId, amount, reason, reference, idempotencyKey, cancellationToken);

    public async Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string currency, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var key = idempotencyKey.StartsWith("refund:", StringComparison.Ordinal)
            ? idempotencyKey["refund:".Length..]
            : idempotencyKey;
        await control.CaptureWalletIntentAsync(scopes, key);
        await control.EnterWalletRefundAsync(cancellationToken);
        if (control.ConsumeWalletOutcomeUnknown())
            throw new InvalidOperationException("Test double simulates an unresolved wallet outcome.");
        return await inner.CreditRefundAsync(userId, amount, currency, reason, reference, idempotencyKey, cancellationToken);
    }

    public Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
        string idempotencyKey, CancellationToken cancellationToken = default) =>
        inner.DebitAsync(userId, amount, reason, reference, idempotencyKey, cancellationToken);

    public Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default) =>
        inner.GetBalanceAsync(userId, cancellationToken);
}

internal sealed class CountingPaymentGateway(IPaymentGateway inner, RefundConcurrencyControl control,
    IServiceScopeFactory scopes) : IPaymentGateway
{
    public string Name => inner.Name;
    public PaymentRedirect Start(decimal amount, string currency) => inner.Start(amount, currency);
    public bool IsSuccessfulCallback(string? status) => inner.IsSuccessfulCallback(status);
    public bool VerifySignature(string token, string? signature) => inner.VerifySignature(token, signature);
    public async Task<GatewayVerification> VerifyAsync(string token, decimal amount,
        CancellationToken cancellationToken = default)
    {
        await control.WaitAtVerificationAsync(cancellationToken);
        return await inner.VerifyAsync(token, amount, cancellationToken);
    }

    public async Task<GatewayRefund> RefundAsync(string token, decimal amount,
        CancellationToken cancellationToken = default)
    {
        control.RecordGatewayRefund(token, amount);
        await control.CaptureGatewayIntentAsync(scopes, token);
        await control.EnterGatewayRefundAsync(cancellationToken);
        if (control.ConsumeGatewayOutcomeOverride() is { } configured)
            return configured;
        return await inner.RefundAsync(token, amount, cancellationToken);
    }
}
