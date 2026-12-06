namespace OnlineShop.Services.Payments.Infrastructure;

internal static class SepVerifyRetryPolicy
{
    internal static readonly TimeSpan VerificationWindow = TimeSpan.FromMinutes(30);

    internal static bool IsRetryEligible(
        SepVerifyAttemptResult result,
        DateTimeOffset verificationStartedAt,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.Outcome != SepVerifyAttemptOutcome.NoResponse || result.NoResponseReason is null)
            return false;

        var deadline = verificationStartedAt + VerificationWindow;
        return now >= verificationStartedAt && now <= deadline;
    }
}
