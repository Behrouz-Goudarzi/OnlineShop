using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class RefreshTokenReplayTests(ApiFixture fixture)
{
    [Fact]
    public async Task Logout_revokes_the_refresh_token_and_access_tokens_expire_within_fifteen_minutes()
    {
        var email = $"logout-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var login = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await login.ExpectAsync(HttpStatusCode.OK, "login before logout");
        var payload = await login.JsonAsync();
        var expiresAt = payload.GetProperty("expiresAt").GetDateTimeOffset();
        var refreshToken = payload.GetProperty("refreshToken").GetString()!;
        Assert.InRange(expiresAt - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));

        using var logout = await fixture.Anonymous.PostJsonAsync("/api/auth/logout", new { refreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var replay = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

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

    [Fact]
    public async Task Concurrent_refreshes_of_the_same_token_allow_only_one_rotation()
    {
        var email = $"refresh-race-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var login = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await login.ExpectAsync(HttpStatusCode.OK, "login before concurrent refresh");
        var originalToken = (await login.JsonAsync()).GetProperty("refreshToken").GetString()!;

        var refreshes = await Task.WhenAll(
            fixture.Anonymous.Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = originalToken }),
            fixture.Anonymous.Client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = originalToken }));
        try
        {
            var winner = Assert.Single(refreshes, response => response.StatusCode == HttpStatusCode.OK);
            Assert.Equal(1, refreshes.Count(response => response.StatusCode == HttpStatusCode.Unauthorized));
            var replacementToken = (await winner.JsonAsync()).GetProperty("refreshToken").GetString()!;
            using var familyReplay = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh",
                new { refreshToken = replacementToken });
            Assert.Equal(HttpStatusCode.Unauthorized, familyReplay.StatusCode);
        }
        finally
        {
            foreach (var response in refreshes)
                response.Dispose();
        }
    }

    [Fact]
    public async Task Changing_password_revokes_refresh_tokens_from_all_existing_sessions()
    {
        var email = $"password-change-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var firstLogin = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await firstLogin.ExpectAsync(HttpStatusCode.OK, "login the first session before password change");
        var firstLoginPayload = await firstLogin.JsonAsync();
        var firstToken = firstLoginPayload.GetProperty("refreshToken").GetString()!;
        using var firstClient = fixture.Factory.CreateClient();
        var firstSession = new Session(firstClient, firstLoginPayload.GetProperty("accessToken").GetString());
        using var secondLogin = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await secondLogin.ExpectAsync(HttpStatusCode.OK, "login a second session before password change");
        var secondToken = (await secondLogin.JsonAsync()).GetProperty("refreshToken").GetString()!;

        using var changePassword = await firstSession.Client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = "Aa@123456", newPassword = "Bb@654321!" });
        Assert.Equal(HttpStatusCode.OK, changePassword.StatusCode);

        using var firstReplay = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken = firstToken });
        using var secondReplay = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken = secondToken });
        Assert.Equal(HttpStatusCode.Unauthorized, firstReplay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, secondReplay.StatusCode);

        using var oldPasswordLogin = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        using var newPasswordLogin = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Bb@654321!" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
    }

    [Fact]
    public async Task Expired_refresh_token_cannot_be_rotated()
    {
        var email = $"expired-refresh-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        using var login = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        await login.ExpectAsync(HttpStatusCode.OK, "login before expiring the refresh token");
        var refreshToken = (await login.JsonAsync()).GetProperty("refreshToken").GetString()!;
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [RefreshTokens] SET [ExpiresAt] = DATEADD(MINUTE, -1, SYSDATETIMEOFFSET()) WHERE [TokenHash] = @hash",
            ("@hash", tokenHash)));

        using var expired = await fixture.Anonymous.PostJsonAsync("/api/auth/refresh", new { refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
    }
}
