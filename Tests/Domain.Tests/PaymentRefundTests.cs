using OnlineShop.Services.Payments.Domain.Refunds;
using OnlineShop.Services.Payments.Domain.Refunds.Enumerations;
using OnlineShop.Services.Payments.Domain.Transactions;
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
    public void A_gateway_refusal_moves_the_refund_to_the_wallet()
    {
        var refund = Request(destination: RefundDestination.Gateway);

        refund.FallBackToWallet("gateway said no", Now.AddMinutes(1));

        Assert.Equal(RefundStatus.Succeeded, refund.Status);
        Assert.Equal(RefundDestination.Wallet, refund.Destination);
        Assert.Equal("wallet:refund-key-1", refund.Reference);
        Assert.Equal("gateway said no", refund.FailureReason);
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
}
