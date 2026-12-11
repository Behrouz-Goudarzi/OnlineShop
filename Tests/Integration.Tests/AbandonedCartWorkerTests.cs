using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Loyalty;
using OnlineShop.Services.Loyalty.Features.AbandonedCarts;
using OnlineShop.Shared.Contracts;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class AbandonedCartWorkerTests(ApiFixture fixture)
{
    private readonly ApiFixture _fixture = fixture;

    [Fact]
    public async Task Sweep_reminds_idle_carts_once_and_disposes_each_scope()
    {
        _fixture.Factory.Notifications.Clear();
        var cartId = TestData.Code("CART");
        await ReportActivityAsync(cartId);
        await SetCartStateAsync(cartId, DateTimeOffset.UtcNow.AddHours(-7));

        var (worker, scopes) = CreateWorker();
        await worker.SweepOnceAsync(CancellationToken.None);

        var cart = await ReadCartAsync(cartId);
        Assert.Equal("Reminded", cart.GetProperty("status").GetString());
        Assert.Equal(1, cart.GetProperty("reminderCount").GetInt32());
        Assert.Single(_fixture.Factory.Notifications.Messages);
        Assert.Equal(NotificationChannel.InApp, _fixture.Factory.Notifications.Messages[0].Channel);
        Assert.Equal(cart.GetProperty("userId").GetGuid().ToString(),
            _fixture.Factory.Notifications.Messages[0].Recipient);
        Assert.Equal(1, scopes.Created);
        Assert.Equal(scopes.Created, scopes.Disposed);

        await worker.SweepOnceAsync(CancellationToken.None);

        cart = await ReadCartAsync(cartId);
        Assert.Equal(1, cart.GetProperty("reminderCount").GetInt32());
        Assert.Single(_fixture.Factory.Notifications.Messages);
        Assert.Equal(2, scopes.Created);
        Assert.Equal(scopes.Created, scopes.Disposed);
    }

    [Fact]
    public async Task Sweep_closes_old_carts_without_sending_a_reminder()
    {
        _fixture.Factory.Notifications.Clear();
        var cartId = TestData.Code("CART");
        await ReportActivityAsync(cartId);
        await SetCartStateAsync(cartId, DateTimeOffset.UtcNow.AddDays(-31));

        var (worker, scopes) = CreateWorker();
        await worker.SweepOnceAsync(CancellationToken.None);

        var cart = await ReadCartAsync(cartId);
        Assert.Equal("Closed", cart.GetProperty("status").GetString());
        Assert.Equal(0, cart.GetProperty("reminderCount").GetInt32());
        Assert.Empty(_fixture.Factory.Notifications.Messages);
        Assert.Equal(1, scopes.Created);
        Assert.Equal(scopes.Created, scopes.Disposed);
    }

    [Fact]
    public async Task Sweep_leaves_recent_converted_and_capped_carts_unchanged()
    {
        _fixture.Factory.Notifications.Clear();
        var recentCartId = TestData.Code("CART");
        var convertedCartId = TestData.Code("CART");
        var cappedCartId = TestData.Code("CART");
        await ReportActivityAsync(recentCartId);
        await ReportActivityAsync(convertedCartId);
        await ReportActivityAsync(cappedCartId);

        var now = DateTimeOffset.UtcNow;
        await SetCartStateAsync(convertedCartId, now.AddHours(-7), status: 3, convertedOrderId: Guid.NewGuid());
        await SetCartStateAsync(cappedCartId, now.AddHours(-7), status: 2, reminderCount: 2,
            lastRemindedAt: now.AddHours(-48));

        var (worker, scopes) = CreateWorker();
        await worker.SweepOnceAsync(CancellationToken.None);

        Assert.Equal("Open", (await ReadCartAsync(recentCartId)).GetProperty("status").GetString());
        var converted = await ReadCartAsync(convertedCartId);
        Assert.Equal("Converted", converted.GetProperty("status").GetString());
        Assert.NotEqual(Guid.Empty, converted.GetProperty("convertedOrderId").GetGuid());
        var capped = await ReadCartAsync(cappedCartId);
        Assert.Equal("Reminded", capped.GetProperty("status").GetString());
        Assert.Equal(2, capped.GetProperty("reminderCount").GetInt32());
        Assert.Empty(_fixture.Factory.Notifications.Messages);
        Assert.Equal(1, scopes.Created);
        Assert.Equal(scopes.Created, scopes.Disposed);
    }

    private async Task ReportActivityAsync(string cartId)
    {
        using var response = await _fixture.Customer.PostJsonAsync("/api/abandoned-carts/activity", new
        {
            cartId,
            value = 250_000m,
            lineCount = 1
        });
        await response.ExpectAsync(HttpStatusCode.OK, "report cart activity");
    }

    private static Task<int> SetCartStateAsync(string cartId, DateTimeOffset lastActivityAt,
        int status = 1, int reminderCount = 0, DateTimeOffset? lastRemindedAt = null,
        Guid? convertedOrderId = null) =>
        Sql.StatementAsync(
            "UPDATE [Loyalty].[AbandonedCarts] SET [LastActivityAt] = @lastActivityAt, [Status] = @status, " +
            "[ReminderCount] = @reminderCount, [LastRemindedAt] = @lastRemindedAt, " +
            "[ConvertedOrderId] = @convertedOrderId WHERE [CartId] = @cartId",
            ("@lastActivityAt", lastActivityAt), ("@status", status), ("@reminderCount", reminderCount),
            ("@lastRemindedAt", lastRemindedAt), ("@convertedOrderId", convertedOrderId), ("@cartId", cartId));

    private async Task<JsonElement> ReadCartAsync(string cartId)
    {
        using var response = await _fixture.BackOffice.Client.GetAsync("/api/admin/abandoned-carts?take=200");
        await response.ExpectAsync(HttpStatusCode.OK, "list abandoned carts");
        var carts = await response.JsonAsync();
        return carts.EnumerateArray()
            .Single(cart => cart.GetProperty("cartId").GetString() == cartId)
            .Clone();
    }

    private (AbandonedCartWorker Worker, TrackingScopeFactory Scopes) CreateWorker()
    {
        var services = _fixture.Factory.Services;
        var scopes = new TrackingScopeFactory(services.GetRequiredService<IServiceScopeFactory>());
        return (new AbandonedCartWorker(scopes,
            services.GetRequiredService<IOptions<LoyaltyOptions>>(),
            services.GetRequiredService<ILogger<AbandonedCartWorker>>()), scopes);
    }

    private sealed class TrackingScopeFactory(IServiceScopeFactory inner) : IServiceScopeFactory
    {
        private int _created;
        private int _disposed;

        public int Created => Volatile.Read(ref _created);
        public int Disposed => Volatile.Read(ref _disposed);

        public IServiceScope CreateScope()
        {
            Interlocked.Increment(ref _created);
            var scope = inner.CreateScope();
            return new TrackingScope(scope, () => Interlocked.Increment(ref _disposed));
        }
    }

    private sealed class TrackingScope(IServiceScope inner, Action onDispose) : IServiceScope
    {
        public IServiceProvider ServiceProvider => inner.ServiceProvider;

        public void Dispose()
        {
            inner.Dispose();
            onDispose();
        }
    }
}
