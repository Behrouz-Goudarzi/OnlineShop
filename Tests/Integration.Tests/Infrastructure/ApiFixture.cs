using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace OnlineShop.Integration.Tests.Infrastructure;

[CollectionDefinition(IntegrationCollection.Name, DisableParallelization = true)]
public sealed class IntegrationCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "integration-api";
}

/// <summary>
/// One test host and one migrated database per test run. Data isolation comes from unique data per
/// test (a fresh product, coupon and customer each time) rather than from recreating the schema,
/// because applying every module's migrations is the expensive part of the setup.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    public TestApiFactory Factory { get; private set; } = null!;

    public Session Anonymous { get; private set; } = null!;
    public Session Admin { get; private set; } = null!;
    public Session BackOffice { get; private set; } = null!;
    public Session Warehouse { get; private set; } = null!;
    public Session Customer { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        Factory = new TestApiFactory();
        Anonymous = new Session(Factory.CreateClient(), null);

        // The first request starts the host: migrations run, then the demo roles and users are seeded.
        using var warmup = await Anonymous.Client.GetAsync("/api/catalog/categories");
        Assert.True(warmup.IsSuccessStatusCode,
            $"The test host did not start: {(int)warmup.StatusCode} {await warmup.Content.ReadAsStringAsync()}");

        Admin = await LoginAsync("admin@onlineshop.local");
        BackOffice = await LoginAsync("backoffice@onlineshop.local");
        Warehouse = await LoginAsync("warehouse@onlineshop.local");
        Customer = await LoginAsync("customer@onlineshop.local", backOfficeEndpoint: false);
    }

    public Task DisposeAsync()
    {
        Factory.Dispose();
        return Task.CompletedTask;
    }

    public async Task<Session> LoginAsync(string email, bool backOfficeEndpoint = true)
    {
        var response = await Anonymous.Client.PostAsJsonAsync(
            backOfficeEndpoint ? "/api/auth/login/backoffice" : "/api/auth/login",
            new { email, password = "Aa@123456" });
        Assert.True(response.IsSuccessStatusCode,
            $"Login failed for {email}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var access = payload.GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(access));
        return new Session(Factory.CreateClient(), access);
    }
}

/// <summary>An HTTP client fixed to one identity, plus the token so tests can also craft raw requests.</summary>
public sealed class Session
{
    public Session(HttpClient client, string? accessToken)
    {
        Client = client;
        AccessToken = accessToken;
        if (!string.IsNullOrWhiteSpace(accessToken))
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    public HttpClient Client { get; }

    public string? AccessToken { get; }
}
