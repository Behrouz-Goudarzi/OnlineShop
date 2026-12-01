using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class OtpAttemptLimitTests(ApiFixture fixture)
{
    [Fact]
    public async Task Otp_code_is_rejected_after_five_incorrect_attempts()
    {
        var email = $"otp-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var requested = await fixture.Anonymous.PostJsonAsync("/api/auth/otp/request", new { email });
        await requested.ExpectAsync(HttpStatusCode.OK, "request a one-time code");
        var code = (await requested.JsonAsync()).GetProperty("developmentCode").GetString()!;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var rejected = await fixture.Anonymous.PostJsonAsync("/api/auth/otp/verify",
                new { email, code = "definitely-wrong" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        }

        using var locked = await fixture.Anonymous.PostJsonAsync("/api/auth/otp/verify", new { email, code });
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
    }
}
