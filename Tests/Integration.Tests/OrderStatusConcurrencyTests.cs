using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Persistence;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class OrderStatusConcurrencyTests(ApiFixture fixture)
{
    [Fact]
    public async Task Same_target_replay_returns_ok_without_repeating_invoice_or_stock_effects()
    {
        var (orderId, productId) = await CreatePendingOrderAsync();

        using var first = await ChangeStatusAsync(orderId, OrderStatus.Paid);
        await first.ExpectAsync(HttpStatusCode.OK, "mark the pending order paid");
        Assert.Equal(1L, await InvoiceCountAsync(orderId));
        Assert.Equal(1L, await SaleCountAsync(orderId));

        using var replay = await ChangeStatusAsync(orderId, OrderStatus.Paid);

        await replay.ExpectAsync(HttpStatusCode.OK, "replay the already-applied paid status");
        Assert.Equal(1L, await InvoiceCountAsync(orderId));
        Assert.Equal(1L, await SaleCountAsync(orderId));
        Assert.Equal(0m, await Sql.ReservedAsync(productId));
    }

    [Fact]
    public async Task Competing_status_updates_return_one_success_and_one_conflict()
    {
        var (orderId, productId) = await CreatePendingOrderAsync();
        var responses = await Task.WhenAll(
            ChangeStatusAsync(orderId, OrderStatus.Paid),
            ChangeStatusAsync(orderId, OrderStatus.Expired));

        try
        {
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.OK));
            Assert.Equal(1, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));

            var status = (int)await Sql.ScalarAsync(
                "SELECT [Status] FROM [Orders].[Orders] WHERE [Id] = @order", ("@order", orderId));
            Assert.Contains(status, new[] { (int)OrderStatus.Paid, (int)OrderStatus.Expired });
            Assert.Equal(status == (int)OrderStatus.Paid ? 1L : 0L, await InvoiceCountAsync(orderId));
            Assert.Equal(status == (int)OrderStatus.Paid ? 1L : 0L, await SaleCountAsync(orderId));
            Assert.Equal(0m, await Sql.ReservedAsync(productId));
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }

    [Fact]
    public async Task Concurrent_database_updates_with_different_targets_reject_the_stale_version()
    {
        var (orderId, _) = await CreatePendingOrderAsync();
        await using var firstScope = fixture.Factory.Services.CreateAsyncScope();
        await using var secondScope = fixture.Factory.Services.CreateAsyncScope();
        var firstDb = firstScope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var secondDb = secondScope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var firstOrder = await LoadOrderAsync(firstDb, orderId);
        var secondOrder = await LoadOrderAsync(secondDb, orderId);

        firstOrder.ChangeStatus(OrderStatus.Paid, "test-first");
        secondOrder.ChangeStatus(OrderStatus.Expired, "test-second");

        await firstDb.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => secondDb.SaveChangesAsync());
    }

    private async Task<(Guid OrderId, Guid ProductId)> CreatePendingOrderAsync()
    {
        var locationId = await TestData.CreateLocationAsync(fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(fixture.BackOffice, "تهران");
        var productId = await TestData.CreateSellableProductAsync(fixture.BackOffice, fixture.Warehouse,
            locationId, price: 1_000_000, stock: 2);
        var customer = await TestData.RegisterCustomerAsync(fixture);
        var placed = await TestData.PlaceOrderAsync(customer, productId, 1, delivery.ZoneId, delivery.MethodId);
        using (placed.Response)
            await placed.Response.ExpectAsync(HttpStatusCode.Created, "create a pending order with a stock hold");

        return (placed.OrderId, productId);
    }

    private Task<HttpResponseMessage> ChangeStatusAsync(Guid orderId, OrderStatus target) =>
        fixture.BackOffice.PutJsonAsync($"/api/orders/{orderId}/status", new { status = (int)target });

    private static Task<Order> LoadOrderAsync(OrdersDbContext db, Guid orderId) =>
        db.Set<Order>()
            .Include(order => order.Lines)
            .Include(order => order.Timeline)
            .SingleAsync(order => order.Id == OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds.OrderId.From(orderId));

    private static Task<long> InvoiceCountAsync(Guid orderId) =>
        Sql.CountAsync("SELECT COUNT_BIG(*) FROM [Accounting].[Invoices] WHERE [OrderId] = @order", ("@order", orderId));

    private static Task<long> SaleCountAsync(Guid orderId) =>
        Sql.CountAsync("SELECT COUNT_BIG(*) FROM [Inventory].[StockLedgerEntries] WHERE [Reference] = @reference",
            ("@reference", $"Order {orderId:N}"));
}
