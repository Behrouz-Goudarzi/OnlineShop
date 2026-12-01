using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class OtpRateLimitTests(ApiFixture fixture)
{
    [Fact]
    public async Task Otp_verification_is_rate_limited_per_ip()
    {
        var email = $"otp-limit-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var factory = new OtpRateLimitFactory();
        using var client = factory.CreateClient();
        var anonymous = new Session(client, null);
        using var requested = await anonymous.PostJsonAsync("/api/auth/otp/request", new { email });
        await requested.ExpectAsync(HttpStatusCode.OK, "request an OTP for the throttling test");

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var rejected = await anonymous.PostJsonAsync("/api/auth/otp/verify",
                new { email, code = "wrong-code" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        }

        using var throttled = await anonymous.PostJsonAsync("/api/auth/otp/verify",
            new { email, code = "wrong-code" });
        Assert.Equal(HttpStatusCode.TooManyRequests, throttled.StatusCode);
        Assert.True(throttled.Headers.Contains("Retry-After"));
    }
}
