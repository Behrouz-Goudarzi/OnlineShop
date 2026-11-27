using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace OnlineShop.Api.Infrastructure.Security;

internal sealed class RateLimitOptions
{
    public int AuthPerMinute { get; set; } = 10;
    public int OtpRequestPerMinute { get; set; } = 5;
    public int OtpVerifyPerMinute { get; set; } = 10;
    public int RefreshPerMinute { get; set; } = 30;
    public int PublicWritePerMinute { get; set; } = 20;
    public int UploadsPerMinute { get; set; } = 30;
}

/// <summary>
/// Per-IP fixed-window limits for the endpoints that are reachable without a bearer token
/// (login, OTP, registration, anonymous cart/contact/advertising writes) and for uploads.
/// </summary>
internal static class RateLimiting
{
    internal static IServiceCollection AddApiRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("RateLimiting").Get<RateLimitOptions>() ?? new RateLimitOptions();

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    type = "https://tools.ietf.org/html/rfc6585#section-4",
                    title = "تعداد درخواست‌ها بیش از حد مجاز است",
                    status = StatusCodes.Status429TooManyRequests,
                    detail = "لطفاً کمی بعد دوباره تلاش کنید."
                }, cancellationToken);
            };

            limiter.AddPolicy("auth", context => FixedWindow(context, options.AuthPerMinute));
            limiter.AddPolicy("otp-request", context => FixedWindow(context, options.OtpRequestPerMinute));
            limiter.AddPolicy("otp-verify", context => FixedWindow(context, options.OtpVerifyPerMinute));
            limiter.AddPolicy("refresh", context => FixedWindow(context, options.RefreshPerMinute));
            limiter.AddPolicy("public-write", context => FixedWindow(context, options.PublicWritePerMinute));
            limiter.AddPolicy("uploads", context => FixedWindow(context, options.UploadsPerMinute));
        });

        return services;
    }

    private static RateLimitPartition<string> FixedWindow(HttpContext context, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, permitLimit),
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
}
