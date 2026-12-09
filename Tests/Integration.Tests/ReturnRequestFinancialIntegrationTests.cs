using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Integration.Tests.Mocks;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class ReturnRequestFinancialIntegrationTests
{
    private readonly ApiFixture _fixture;

    public ReturnRequestFinancialIntegrationTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task Creating_a_return_request_does_not_start_financial_effects_or_change_inventory()
    {
        var mocks = new FinancialServiceMocks();
        using var factory = _fixture.Factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(mocks.Replace));
        using var client = factory.CreateClient();
        var customer = new Session(client, _fixture.Customer.AccessToken);

        var locationId = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var productId = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            locationId, price: 120_000, stock: 10);
        var inventoryOnHandBefore = await Sql.OnHandAsync(productId);
        var inventoryEntriesBefore = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product",
            ("@product", productId));

        var identity = await customer.GetAsync("/api/auth/me");
        await identity.ExpectAsync(HttpStatusCode.OK, "read the customer identity for the order fixture");
        var customerId = (await identity.JsonAsync()).GetProperty("id").GetGuid();
        var orderId = await SeedDeliveredOrderAsync(factory.Services, customerId, productId);

        using var response = await customer.PostJsonAsync("/api/returns", new
        {
            orderId,
            reason = ReturnReason.CustomerChangedMind,
            reasonNote = "Return request boundary test",
            destination = RefundDestination.Wallet,
            lines = new[] { new { productId, quantity = 1m } }
        });

        await response.ExpectAsync(HttpStatusCode.Created, "create a return request for the delivered order");
        var result = await response.JsonAsync();
        Assert.Equal(orderId, result.GetProperty("orderId").GetGuid());
        Assert.Equal("Requested", result.GetProperty("status").GetString());
        Assert.Single(result.GetProperty("lines").EnumerateArray());

        Assert.Equal(0, mocks.PaymentRefundWallet.CreditCalls);
        Assert.Equal(0, mocks.PaymentRefundWallet.FindCalls);
        Assert.Equal(0, mocks.Wallet.CreditCalls);
        Assert.Equal(0, mocks.Wallet.RefundCreditCalls);
        Assert.Equal(0, mocks.Wallet.DebitCalls);
        Assert.Equal(0, mocks.Loyalty.ClawbackCalls);
        Assert.Equal(0, mocks.Returns.RequestCalls);
        Assert.Equal(0, mocks.Returns.FindCalls);
        Assert.Equal(inventoryOnHandBefore, await Sql.OnHandAsync(productId));
        Assert.Equal(inventoryEntriesBefore, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product",
            ("@product", productId)));
    }

    private static async Task<Guid> SeedDeliveredOrderAsync(IServiceProvider services, Guid customerId, Guid productId)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = Order.Create(customerId, "Return request financial boundary test");
        order.AddLine(CatalogProductId.From(productId), $"Product {productId:N}", 120_000m, 1m);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("test-payment");
        order.ChangeStatus(OrderStatus.Processing, "test-operator");
        order.ChangeStatus(OrderStatus.Shipped, "test-operator");
        order.ChangeStatus(OrderStatus.Delivered, "test-operator");
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order.Id.Value;
    }
}
