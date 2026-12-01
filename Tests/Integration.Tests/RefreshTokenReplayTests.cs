using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class RefreshTokenReplayTests(ApiFixture fixture)
{
    [Fact]
    public async Task Reusing_a_rotated_refresh_token_revokes_the_entire_family()
    {
        var email = $"refresh-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var login = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await login.ExpectAsync(HttpStatusCode.OK, "login before refresh rotation");
        var originalToken = (await login.JsonAsync()).GetProperty("refreshToken").GetString()!;

        using var rotated = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken = originalToken });
        await rotated.ExpectAsync(HttpStatusCode.OK, "rotate the refresh token");
        var replacementToken = (await rotated.JsonAsync()).GetProperty("refreshToken").GetString()!;
        Assert.NotEqual(originalToken, replacementToken);

        using var replay = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken = originalToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);

        using var familyCheck = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken = replacementToken });
        Assert.Equal(HttpStatusCode.Unauthorized, familyCheck.StatusCode);
    }
}
