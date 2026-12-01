using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class ImpersonationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Impersonation_is_read_only_and_the_start_is_audited()
    {
        var email = $"impersonated-{Guid.NewGuid():N}@onlineshop.local";
        var target = await TestData.RegisterCustomerAsync(fixture, email);
        using var targetIdentity = await target.GetAsync("/api/auth/me");
        var targetId = (await targetIdentity.JsonAsync()).GetProperty("id").GetString()!;
        using var administratorIdentity = await fixture.Admin.GetAsync("/api/auth/me");
        var administratorId = (await administratorIdentity.JsonAsync()).GetProperty("id").GetString()!;

        using var started = await fixture.Admin.PostJsonAsync($"/api/admin/impersonate/{targetId}", new { });
        await started.ExpectAsync(HttpStatusCode.OK, "start an impersonation session");
        var session = await started.JsonAsync();
        Assert.True(session.GetProperty("readOnly").GetBoolean());
        Assert.Equal(targetId, session.GetProperty("impersonatedUserId").GetString());

        using var impersonatedClient = fixture.Factory.CreateClient();
        var impersonated = new Session(impersonatedClient, session.GetProperty("accessToken").GetString());
        using var visibleProfile = await impersonated.GetAsync("/api/auth/me");
        Assert.Equal(targetId, (await visibleProfile.JsonAsync()).GetProperty("id").GetString());

        using var attemptedWrite = await impersonated.PutJsonAsync("/api/auth/me", new { displayName = "Changed by admin" });
        Assert.Equal(HttpStatusCode.Forbidden, attemptedWrite.StatusCode);
        Assert.Equal("auth.impersonation_read_only", await attemptedWrite.ProblemCodeAsync());

        using var audit = await fixture.Admin.GetAsync(
            $"/api/admin/audit?entityType=impersonate&actorId={Uri.EscapeDataString(administratorId)}");
        await audit.ExpectAsync(HttpStatusCode.OK, "read the impersonation audit entry");
        var entries = (await audit.JsonAsync()).GetProperty("items").EnumerateArray();
        Assert.Contains(entries, entry =>
            entry.GetProperty("entityId").GetString() == targetId
            && entry.GetProperty("actorId").GetString() == administratorId
            && entry.GetProperty("action").GetString() == $"POST /api/admin/impersonate/{targetId}");
    }
}
