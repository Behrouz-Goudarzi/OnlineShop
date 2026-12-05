using System.Collections.Concurrent;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Payments;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Domain.Transactions.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Features.Verification;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Services.Payments.Persistence;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class PaymentVerificationRetryPersistenceTests
{
    [LocalDbMigrationFact]
    public async Task Transient_verification_retries_are_persisted_atomically_in_an_isolated_database()
    {
        var gateway = new TransientVerificationGateway();
        using var factory = new RetryPersistenceApiFactory(gateway);
        using var client = factory.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login/backoffice",
            new { email = "admin@onlineshop.local", password = "Aa@123456" });
        Assert.True(login.IsSuccessStatusCode, await login.Content.ReadAsStringAsync());
        var loginBody = await login.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        var staff = new Session(factory.CreateClient(), loginBody.GetProperty("accessToken").GetString());
        var channelId = await TestData.CreatePaymentChannelAsync(staff);

        var paymentId = await CreatePendingPaymentAsync(factory, channelId);
        var retryDelays = new[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(4) };
        for (var attempt = 0; attempt < 4; attempt++)
        {
            if (attempt > 0)
            {
                await using var makeDueScope = factory.Services.CreateAsyncScope();
                var makeDueDb = makeDueScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
                await makeDueDb.Set<PaymentTransaction>()
                    .Where(transaction => transaction.Id == PaymentTransactionId.From(paymentId))
                    .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.NextVerificationAtUtc,
                        DateTimeOffset.UtcNow.AddSeconds(-1)));
            }

            await using var workerScope = factory.Services.CreateAsyncScope();
            var services = workerScope.ServiceProvider;
            var touched = await PaymentVerificationWorker.VerifyPendingAsync(services,
                services.GetRequiredService<IOptions<PaymentsOptions>>().Value, CancellationToken.None);
            Assert.Equal(0, touched);

            await using var reloadScope = factory.Services.CreateAsyncScope();
            var persisted = await reloadScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(paymentId));
            var refundExists = await reloadScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<Refund>().AsNoTracking().AnyAsync(refund => refund.PaymentTransactionId == paymentId);
            Assert.Equal(PaymentTransactionStatus.Pending, persisted.Status);
            Assert.False(refundExists);
            Assert.Equal(attempt == 0 ? 0 : attempt, persisted.CompletedVerificationRetries);
            Assert.Equal(attempt == 3, persisted.RequiresManualVerification);
            if (attempt < 3)
            {
                var callFinishedAt = gateway.CallFinishedAtUtc[attempt];
                Assert.NotNull(persisted.NextVerificationAtUtc);
                Assert.InRange((persisted.NextVerificationAtUtc!.Value - callFinishedAt - retryDelays[attempt])
                    .TotalMilliseconds, 0, 3000);
            }
            else
                Assert.Null(persisted.NextVerificationAtUtc);
        }
        Assert.Equal(4, gateway.CallFinishedAtUtc.Count);

        var racePaymentId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction candidate;
        await using (var snapshotScope = factory.Services.CreateAsyncScope())
        {
            var db = snapshotScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            candidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId));
        }

        var firstFailureAt = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero);
        var writerTasks = new[]
        {
            RecordFromSeparateScopeAsync(factory, candidate, firstFailureAt),
            RecordFromSeparateScopeAsync(factory, candidate, firstFailureAt.AddSeconds(1))
        };
        var writerResults = await Task.WhenAll(writerTasks);
        Assert.Equal(1, writerResults.Sum());

        await using (var forceDueScope = factory.Services.CreateAsyncScope())
        {
            var db = forceDueScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await db.Set<PaymentTransaction>()
                .Where(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId))
                .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.NextVerificationAtUtc,
                    new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero)));
        }
        await using (var staleWriterScope = factory.Services.CreateAsyncScope())
        {
            var db = staleWriterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, candidate,
                firstFailureAt.AddMinutes(10), CancellationToken.None));
        }
        await using (var verifyStaleScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyStaleScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(racePaymentId));
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Equal(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero), persisted.NextVerificationAtUtc);
        }

        var changedStatusId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction changedStatusCandidate;
        await using (var readScope = factory.Services.CreateAsyncScope())
        {
            var db = readScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            changedStatusCandidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(changedStatusId));
        }
        await using (var changeScope = factory.Services.CreateAsyncScope())
        {
            var db = changeScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            var transaction = await db.Set<PaymentTransaction>()
                .SingleAsync(item => item.Id == PaymentTransactionId.From(changedStatusId));
            transaction.Fail("changed after candidate selection", DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }
        await using (var staleScope = factory.Services.CreateAsyncScope())
        {
            var db = staleScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, changedStatusCandidate,
                firstFailureAt, CancellationToken.None));
        }
        await using (var verifyChangedScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyChangedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(changedStatusId));
            Assert.Equal(PaymentTransactionStatus.Failed, persisted.Status);
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Null(persisted.NextVerificationAtUtc);
            Assert.False(persisted.RequiresManualVerification);
        }

        var manualId = await CreatePendingPaymentAsync(factory, channelId);
        PaymentTransaction manualCandidate;
        await using (var readScope = factory.Services.CreateAsyncScope())
        {
            var db = readScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            manualCandidate = await db.Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(manualId));
        }
        await using (var markManualScope = factory.Services.CreateAsyncScope())
        {
            var db = markManualScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            await db.Set<PaymentTransaction>().Where(transaction => transaction.Id == PaymentTransactionId.From(manualId))
                .ExecuteUpdateAsync(update => update.SetProperty(transaction => transaction.RequiresManualVerification, true));
        }
        await using (var manualWriterScope = factory.Services.CreateAsyncScope())
        {
            var db = manualWriterScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            Assert.Equal(0, await PaymentVerificationWorker.RecordTransientFailureAsync(db, manualCandidate,
                firstFailureAt, CancellationToken.None));
        }
        await using (var verifyManualScope = factory.Services.CreateAsyncScope())
        {
            var persisted = await verifyManualScope.ServiceProvider.GetRequiredService<PaymentsDbContext>()
                .Set<PaymentTransaction>().AsNoTracking()
                .SingleAsync(transaction => transaction.Id == PaymentTransactionId.From(manualId));
            Assert.Equal(PaymentTransactionStatus.Pending, persisted.Status);
            Assert.Equal(0, persisted.CompletedVerificationRetries);
            Assert.Null(persisted.NextVerificationAtUtc);
            Assert.True(persisted.RequiresManualVerification);
        }
    }

    [LocalDbMigrationFact]
    public async Task A_known_gateway_result_is_committed_after_the_request_cancellation_token_is_cancelled()
    {
        using var cancellation = new CancellationTokenSource();
        var gateway = new CancelAfterKnownVerificationGateway(cancellation);
        using var factory = new RetryPersistenceApiFactory(gateway);
        using var client = factory.CreateClient();
        var channelId = Guid.NewGuid();
        var firstPaymentId = Guid.NewGuid();
        var secondPaymentId = Guid.NewGuid();
        var firstOrderId = Guid.NewGuid();
        var secondOrderId = Guid.NewGuid();
        var firstToken = $"cancel-result-{firstPaymentId:N}";
        var secondToken = $"cancel-result-{secondPaymentId:N}";
        await using (var seedScope = factory.Services.CreateAsyncScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
            foreach (var item in new[]
            {
                (PaymentId: firstPaymentId, OrderId: firstOrderId, Token: firstToken,
                    CreatedAt: DateTimeOffset.UtcNow.AddDays(-2).AddMinutes(-2)),
                (PaymentId: secondPaymentId, OrderId: secondOrderId, Token: secondToken,
                    CreatedAt: DateTimeOffset.UtcNow.AddDays(-2).AddMinutes(-1))
            })
            {
                db.Set<PaymentTransaction>().Add(PaymentTransaction.Create(item.PaymentId, item.OrderId,
                    PaymentChannelId.From(channelId), 100m, "IRR", item.Token, item.CreatedAt));
                var startedAttempt = PaymentStartAttempt.Create(item.PaymentId, item.OrderId, channelId, 100m,
                    "IRR", item.CreatedAt);
                startedAttempt.MarkStarted(item.Token, "https://gateway.invalid/payment");
                db.Set<PaymentStartAttempt>().Add(startedAttempt);
            }
            await db.SaveChangesAsync();
        }

        await using (var workerScope = factory.Services.CreateAsyncScope())
        {
            var services = workerScope.ServiceProvider;
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => PaymentVerificationWorker.VerifyPendingAsync(
                services, new PaymentsOptions { VerifyAfterMinutes = 1, AbandonAfterMinutes = 10 }, cancellation.Token));
        }

        await using var checkScope = factory.Services.CreateAsyncScope();
        var checkDb = checkScope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        var transaction = await checkDb.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == PaymentTransactionId.From(firstPaymentId));
        var attempt = await checkDb.Set<PaymentStartAttempt>().AsNoTracking().SingleAsync(item => item.Id == firstPaymentId);
        var untouched = await checkDb.Set<PaymentTransaction>().AsNoTracking()
            .SingleAsync(item => item.Id == PaymentTransactionId.From(secondPaymentId));
        var untouchedAttempt = await checkDb.Set<PaymentStartAttempt>().AsNoTracking()
            .SingleAsync(item => item.Id == secondPaymentId);
        Assert.True(cancellation.IsCancellationRequested);
        Assert.Equal(1, gateway.Calls);
        Assert.Equal(PaymentTransactionStatus.Failed, transaction.Status);
        Assert.Equal(PaymentStartAttemptStatus.Completed, attempt.Status);
        Assert.Equal(PaymentTransactionStatus.Pending, untouched.Status);
        Assert.Equal(PaymentStartAttemptStatus.Started, untouchedAttempt.Status);
    }

    private static async Task<Guid> CreatePendingPaymentAsync(TestApiFactory factory, Guid channelId)
    {
        var paymentId = Guid.NewGuid();
        var transaction = PaymentTransaction.Create(paymentId, Guid.NewGuid(), PaymentChannelId.From(channelId),
            100m, "IRR", $"retry-{paymentId:N}", DateTimeOffset.UtcNow.AddDays(-2));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PaymentsDbContext>();
        db.Set<PaymentTransaction>().Add(transaction);
        await db.SaveChangesAsync();
        return paymentId;
    }

    private static async Task<int> RecordFromSeparateScopeAsync(TestApiFactory factory, PaymentTransaction candidate,
        DateTimeOffset failureAtUtc)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await PaymentVerificationWorker.RecordTransientFailureAsync(
            scope.ServiceProvider.GetRequiredService<PaymentsDbContext>(), candidate, failureAtUtc,
            CancellationToken.None);
    }

    private sealed class RetryPersistenceApiFactory(IPaymentGateway gateway)
        : TestApiFactory($"OnlineShopRetry_{Guid.NewGuid():N}")
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IPaymentGateway>();
                services.AddSingleton<IPaymentGateway>(gateway);
            });
        }
    }

    private sealed class CancelAfterKnownVerificationGateway(CancellationTokenSource cancellation) : IPaymentGateway
    {
        private int _calls;
        public int Calls => Volatile.Read(ref _calls);
        public string Name => "Cancellation result test gateway";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => false;
        public bool VerifySignature(string token, string? signature) => false;
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _calls);
            cancellation.Cancel();
            return Task.FromResult(new GatewayVerification(false, null, "declined"));
        }
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class TransientVerificationGateway : IPaymentGateway
    {
        private readonly ConcurrentQueue<DateTimeOffset> _callFinishedAtUtc = new();
        public IReadOnlyList<DateTimeOffset> CallFinishedAtUtc => _callFinishedAtUtc.ToArray();
        public string Name => "Transient verification test gateway";
        public PaymentRedirect Start(decimal amount, string currency) => throw new NotSupportedException();
        public bool IsSuccessfulCallback(string? status) => false;
        public bool VerifySignature(string token, string? signature) => false;
        public Task<GatewayVerification> VerifyAsync(string token, decimal amount,
            CancellationToken cancellationToken = default)
        {
            _callFinishedAtUtc.Enqueue(DateTimeOffset.UtcNow);
            throw new PaymentGatewayUnavailableException("Simulated transient verification failure.");
        }
        public Task<GatewayRefund> RefundAsync(string token, decimal amount,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
