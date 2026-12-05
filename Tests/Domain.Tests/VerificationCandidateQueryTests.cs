using System.Reflection;
using OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;
using OnlineShop.Services.Payments.Domain.Transactions;
using OnlineShop.Services.Payments.Features.Verification;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class VerificationCandidateQueryTests
{
    [Fact]
    public void Future_due_rows_do_not_consume_the_batch_and_due_at_now_is_eligible()
    {
        var now = Utc(2026, 12, 6, 10, 30);
        var verifyBefore = now.AddMinutes(-30);
        var blocked = Enumerable.Range(0, 100)
            .Select(index => WithRetryState(Create(verifyBefore.AddMinutes(-index - 1)),
                nextVerificationAtUtc: now.AddTicks(1)))
            .ToArray();
        var dueNow = WithRetryState(Create(verifyBefore.AddMinutes(-101)), nextVerificationAtUtc: now);

        var selected = PaymentVerificationWorker.QueryVerificationCandidates(
            blocked.Append(dueNow).AsQueryable(), now, verifyBefore).ToArray();

        Assert.Collection(selected, transaction => Assert.Same(dueNow, transaction));
    }

    [Fact]
    public void Manual_rows_are_excluded_and_null_due_still_requires_the_initial_age_threshold()
    {
        var now = Utc(2026, 12, 6, 10, 30);
        var verifyBefore = now.AddMinutes(-30);
        var manualPastDue = WithRetryState(Create(verifyBefore.AddMinutes(-3)),
            nextVerificationAtUtc: now.AddMinutes(-1), requiresManualVerification: true);
        var youngWithoutDue = Create(verifyBefore.AddTicks(1));
        var oldWithoutDue = Create(verifyBefore);

        var selected = PaymentVerificationWorker.QueryVerificationCandidates(
            new[] { manualPastDue, youngWithoutDue, oldWithoutDue }.AsQueryable(), now, verifyBefore).ToArray();

        Assert.Collection(selected, transaction => Assert.Same(oldWithoutDue, transaction));
    }

    [Fact]
    public void More_than_one_hundred_eligible_rows_returns_the_one_hundred_oldest()
    {
        var now = Utc(2026, 12, 6, 10, 30);
        var verifyBefore = now.AddMinutes(-30);
        var transactions = Enumerable.Range(0, 101)
            .Select(index => Create(verifyBefore.AddMinutes(index - 101)))
            .ToArray();

        var selected = PaymentVerificationWorker.QueryVerificationCandidates(
            transactions.AsQueryable(), now, verifyBefore).ToArray();

        Assert.Equal(100, selected.Length);
        for (var index = 0; index < 100; index++)
            Assert.Same(transactions[index], selected[index]);
    }

    private static PaymentTransaction Create(DateTimeOffset createdAt) => PaymentTransaction.Create(
        Guid.NewGuid(), PaymentChannelId.From(Guid.NewGuid()), 100m, "IRR", Guid.NewGuid().ToString("N"), createdAt);

    private static PaymentTransaction WithRetryState(PaymentTransaction transaction,
        DateTimeOffset? nextVerificationAtUtc, bool requiresManualVerification = false)
    {
        SetPrivateProperty(transaction, nameof(PaymentTransaction.NextVerificationAtUtc), nextVerificationAtUtc);
        SetPrivateProperty(transaction, nameof(PaymentTransaction.RequiresManualVerification), requiresManualVerification);
        return transaction;
    }

    private static void SetPrivateProperty<T>(PaymentTransaction transaction, string propertyName, T value) =>
        typeof(PaymentTransaction).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(transaction, value);

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);
}
