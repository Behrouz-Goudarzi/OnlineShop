using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Features.Refunds;
using OnlineShop.Services.Payments.Infrastructure;
using OnlineShop.Shared.Contracts;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// Pending test IDs turned into real tests: T-PAY-001 (a refund never exceeds what was paid),
/// T-PAY-002 (a gateway refusal falls back to the wallet), T-PAY-003 (a completed refund cannot be
/// completed twice) and the append-only callback audit.
/// </summary>
public sealed class PaymentRefundTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid OrderId = Guid.Parse("55555555-5555-5555-5555-555555555555");

    private static Refund Request(decimal amount = 100_000, RefundDestination destination = RefundDestination.Wallet,
        string key = "refund-key-1") =>
        Refund.Request(OrderId, Guid.NewGuid(), amount, "IRR", destination, "انصراف مشتری", key, Now);

    [Fact] // T-PAY-001
    public void A_refund_cannot_exceed_what_was_paid()
    {
        var refund = Request(amount: 150_000);

        var error = Assert.Throws<InvalidOperationException>(() => refund.EnsureWithinPaid(paid: 100_000, alreadyRefunded: 0));

        Assert.Contains("exceeds", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact] // T-PAY-001
    public void A_refund_counts_what_was_already_refunded()
    {
        var refund = Request(amount: 60_000);

        Assert.Throws<InvalidOperationException>(() => refund.EnsureWithinPaid(paid: 100_000, alreadyRefunded: 50_000));
        refund.EnsureWithinPaid(paid: 100_000, alreadyRefunded: 40_000);
    }

    [Fact] // T-PAY-001
    public void Nothing_can_be_refunded_when_nothing_was_paid()
    {
        var refund = Request();

        Assert.Throws<InvalidOperationException>(() => refund.EnsureWithinPaid(paid: 0, alreadyRefunded: 0));
    }

    [Fact]
    public void A_refund_must_be_positive_and_keyed()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Request(amount: 0));
        Assert.Throws<ArgumentException>(() => Request(key: "  "));
    }

    [Fact] // T-PAY-002
    public void Routing_a_refused_gateway_refund_to_wallet_does_not_complete_it()
    {
        var refund = Request(destination: RefundDestination.Gateway);

        refund.RouteToWalletFallback("gateway said no");

        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Equal(RefundDestination.Wallet, refund.Destination);
        Assert.Equal(RefundDestination.Gateway, refund.RequestedDestination);
        Assert.Null(refund.Reference);
        Assert.Null(refund.CompletedAt);
        Assert.Equal("gateway said no", refund.FailureReason);
    }

    [Fact]
    public async Task Wallet_refund_succeeds_only_after_credit_for_order_owner_and_exact_amount()
    {
        var wallet = new RecordingWalletService(WalletMovement.Ok(25_000));
        var completion = new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance);
        var refund = Request(amount: 12_345, destination: RefundDestination.Wallet, key: "wallet-credit-key");
        var customerId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        var result = await completion.CompleteAsync(refund, customerId, null, Now, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(RefundStatus.Succeeded, refund.Status);
        Assert.Equal(RefundDestination.Wallet, refund.Destination);
        Assert.Equal(Now, refund.CompletedAt);
        Assert.Equal("wallet:refund:wallet-credit-key", refund.Reference);
        Assert.Equal(1, wallet.CreditCalls);
        Assert.Equal(customerId, wallet.CustomerId);
        Assert.Equal(12_345m, wallet.Amount);
        Assert.Equal("IRR", wallet.Currency);
        Assert.Equal("refund:wallet-credit-key", wallet.IdempotencyKey);
    }

    [Fact]
    public async Task Rejected_wallet_credit_keeps_refund_pending_without_completion_time()
    {
        var wallet = new RecordingWalletService(WalletMovement.Failed("wallet.unavailable", "unavailable", 0));
        var refund = Request(destination: RefundDestination.Wallet);

        var result = await new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance).CompleteAsync(refund, Guid.NewGuid(), null, Now,
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Null(refund.CompletedAt);
        Assert.Null(refund.Reference);
        Assert.Equal(1, wallet.CreditCalls);
    }

    [Fact]
    public async Task Guest_wallet_refund_stays_pending_without_creating_a_credit()
    {
        var wallet = new RecordingWalletService(WalletMovement.Ok(10_000));
        var refund = Request(destination: RefundDestination.Wallet);

        var result = await new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance).CompleteAsync(refund, null, null, Now,
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Null(refund.CompletedAt);
        Assert.Equal(0, wallet.CreditCalls);
    }

    [Fact]
    public async Task Definitive_gateway_decline_falls_back_only_after_successful_wallet_credit()
    {
        var customerId = Guid.NewGuid();
        var wallet = new RecordingWalletService(WalletMovement.Ok(100_000));
        var refund = Request(destination: RefundDestination.Gateway, key: "declined-key");

        var result = await new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance).CompleteAsync(refund, customerId,
            GatewayRefund.Declined("declined"), Now, CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.Equal(RefundDestination.Wallet, refund.Destination);
        Assert.Equal(RefundDestination.Gateway, refund.RequestedDestination);
        Assert.Equal(RefundStatus.Succeeded, refund.Status);
        Assert.Equal(Now, refund.CompletedAt);
        Assert.Equal("wallet:refund:declined-key", refund.Reference);
        Assert.Equal(customerId, wallet.CustomerId);
        Assert.Equal(100_000m, wallet.Amount);
        Assert.Equal("IRR", wallet.Currency);
        Assert.Equal("refund:declined-key", wallet.IdempotencyKey);
        Assert.Equal(1, wallet.CreditCalls);
    }

    [Fact]
    public async Task Unknown_gateway_refund_result_stays_pending_and_never_credits_wallet()
    {
        var wallet = new RecordingWalletService(WalletMovement.Ok(100_000));
        var refund = Request(destination: RefundDestination.Gateway);

        var result = await new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance).CompleteAsync(refund, Guid.NewGuid(),
            GatewayRefund.Unknown("timeout"), Now, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal(RefundDestination.Gateway, refund.Destination);
        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Null(refund.CompletedAt);
        Assert.Null(refund.Reference);
        Assert.Equal(0, wallet.CreditCalls);
    }

    [Fact]
    public async Task Replaying_an_unknown_gateway_result_never_reports_a_completed_refund()
    {
        var wallet = new RecordingWalletService(WalletMovement.Ok(100_000));
        var completion = new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance);
        var refund = Request(destination: RefundDestination.Gateway);

        var first = await completion.CompleteAsync(refund, Guid.NewGuid(), GatewayRefund.Unknown("timeout"), Now,
            CancellationToken.None);
        var replay = await completion.CompleteAsync(refund, Guid.NewGuid(), GatewayRefund.Unknown("timeout"),
            Now.AddMinutes(1), CancellationToken.None);

        Assert.False(first.Succeeded);
        Assert.False(replay.Succeeded);
        Assert.Equal(RefundStatus.Requested, refund.Status);
        Assert.Null(refund.CompletedAt);
        Assert.Equal(0, wallet.CreditCalls);
    }

    [Fact]
    public async Task Replaying_a_successful_refund_does_not_create_a_second_wallet_movement()
    {
        var wallet = new RecordingWalletService(WalletMovement.Ok(100_000));
        var completion = new RefundCompletionService(wallet, NullLogger<RefundCompletionService>.Instance);
        var refund = Request(destination: RefundDestination.Wallet);

        await completion.CompleteAsync(refund, Guid.NewGuid(), null, Now, CancellationToken.None);
        var replay = await completion.CompleteAsync(refund, Guid.NewGuid(), null, Now.AddMinutes(1),
            CancellationToken.None);

        Assert.True(replay.Succeeded);
        Assert.Equal(1, wallet.CreditCalls);
        Assert.Equal(Now, refund.CompletedAt);
    }

    [Fact] // T-PAY-003
    public void Completing_a_refund_twice_keeps_the_first_result()
    {
        var refund = Request();
        refund.Complete("gateway:1", Now);

        refund.Complete("gateway:2", Now.AddMinutes(5));

        Assert.Equal("gateway:1", refund.Reference);
        Assert.Equal(Now, refund.CompletedAt);
    }

    [Fact] // T-PAY-003
    public void A_failed_refund_cannot_be_completed()
    {
        var refund = Request();
        refund.Fail("provider down", Now);

        Assert.Throws<InvalidOperationException>(() => refund.Complete("gateway:1", Now.AddMinutes(1)));
        Assert.Equal(RefundStatus.Failed, refund.Status);
    }

    [Fact]
    public void A_gateway_callback_is_stored_with_its_outcome()
    {
        var callback = GatewayCallback.Record("tok-1", "success", "sig-1", "{\"token\":\"tok-1\"}", "settled", Now);

        Assert.Equal("tok-1", callback.Token);
        Assert.Equal("settled", callback.Outcome);
        Assert.Equal(Now, callback.ReceivedAt);
    }

    [Fact]
    public void A_huge_callback_body_is_truncated_instead_of_failing()
    {
        var callback = GatewayCallback.Record("tok-2", "success", null, new string('x', 5000), "settled", Now);

        Assert.Equal(4000, callback.RawBody.Length);
    }

    private sealed class RecordingWalletService(WalletMovement creditResult) : IWalletService
    {
        public int CreditCalls { get; private set; }
        public Guid? CustomerId { get; private set; }
        public decimal Amount { get; private set; }
        public string? Currency { get; private set; }
        public string? IdempotencyKey { get; private set; }

        public Task<WalletMovement> CreditAsync(Guid userId, decimal amount, string reason, string reference,
            string idempotencyKey, CancellationToken cancellationToken = default)
        {
            CreditCalls++;
            CustomerId = userId;
            Amount = amount;
            IdempotencyKey = idempotencyKey;
            return Task.FromResult(creditResult);
        }

        public Task<WalletMovement> CreditRefundAsync(Guid userId, decimal amount, string currency, string reason, string reference,
            string idempotencyKey, CancellationToken cancellationToken = default)
        {
            Currency = currency;
            return CreditAsync(userId, amount, reason, reference, idempotencyKey, cancellationToken);
        }

        public Task<WalletMovement> DebitAsync(Guid userId, decimal amount, string reason, string reference,
            string idempotencyKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(creditResult.Balance);
    }
}
