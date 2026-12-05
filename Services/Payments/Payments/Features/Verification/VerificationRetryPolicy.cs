namespace OnlineShop.Services.Payments.Features.Verification;

internal enum VerificationRetryDecision
{
    Retry,
    ManualVerification
}

internal static class VerificationRetryPolicy
{
    private const int MaximumRetries = 3;

    internal static VerificationRetryDecision DecideAfterTransientFailure(int completedRetries) =>
        completedRetries >= MaximumRetries
            ? VerificationRetryDecision.ManualVerification
            : VerificationRetryDecision.Retry;

    internal static DateTimeOffset? GetNextRetryAtUtc(int completedRetries, DateTimeOffset failureCompletedAtUtc)
    {
        if (DecideAfterTransientFailure(completedRetries) == VerificationRetryDecision.ManualVerification)
            return null;

        var delay = completedRetries switch
        {
            0 => TimeSpan.FromMinutes(1),
            1 => TimeSpan.FromMinutes(2),
            2 => TimeSpan.FromMinutes(4),
            _ => throw new ArgumentOutOfRangeException(nameof(completedRetries))
        };

        return failureCompletedAtUtc.ToUniversalTime().Add(delay);
    }
}
