using OnlineShop.Services.Payments.Features.Verification;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class VerificationRetryPolicyTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Transient_failure_allows_at_most_three_completed_retries(
        int completedRetries,
        bool retryExpected)
    {
        Assert.Equal(retryExpected,
            VerificationRetryPolicy.DecideAfterTransientFailure(completedRetries) == VerificationRetryDecision.Retry);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, null)]
    public void Retry_due_time_uses_the_next_backoff_from_failure_completion(
        int completedRetries,
        int? expectedDelayMinutes)
    {
        var failureCompletedAtUtc = new DateTimeOffset(2026, 12, 6, 10, 30, 0, TimeSpan.Zero);

        var dueAt = VerificationRetryPolicy.GetNextRetryAtUtc(completedRetries, failureCompletedAtUtc);

        Assert.Equal(expectedDelayMinutes is null
            ? null
            : failureCompletedAtUtc.AddMinutes(expectedDelayMinutes.Value), dueAt);
    }
}
