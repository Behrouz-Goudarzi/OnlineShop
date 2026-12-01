using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class AccountLockoutTests(ApiFixture fixture)
{
    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_for_fifteen_minutes()
    {
        var email = $"lockout-{Guid.NewGuid():N}@onlineshop.local";
        await TestData.RegisterCustomerAsync(fixture, email);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var rejected = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
                new { email, password = "Wrong-password-123!" });
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        }

        var remainingSeconds = await Sql.ScalarAsync(
            "SELECT DATEDIFF_BIG(SECOND, SYSDATETIMEOFFSET(), [LockoutEnd]) FROM [AspNetUsers] WHERE [Email] = @email",
            ("@email", email));
        Assert.InRange(remainingSeconds, 1m, 900m);

        using var correctPassword = await fixture.Anonymous.PostJsonAsync("/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.Equal((HttpStatusCode)423, correctPassword.StatusCode);
    }
}
