using System.Net;
using System.Text;
using System.Text.Json;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class DashboardReportTests(ApiFixture fixture)
{
    [Fact]
    public async Task Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window()
    {
        await TestData.EnsureSalesAccountsAsync(fixture.Admin);
        var customer = await TestData.RegisterCustomerAsync(fixture);
        var location = await TestData.CreateLocationAsync(fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(fixture.BackOffice, fixture.Warehouse,
            location, 1_500_000, stock: 5);
        var delivery = await TestData.CreateDeliveryAsync(fixture.BackOffice, "تهران");
        var channel = await TestData.CreatePaymentChannelAsync(fixture.BackOffice);

        var (placed, orderId) = await TestData.PlaceOrderAsync(customer, product, 2,
            delivery.ZoneId, delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "place the dashboard's paid order");
        var (token, signature) = await TestData.StartPaymentAsync(customer, orderId, channel);
        using var settled = await TestData.ConfirmPaymentAsync(customer, token, signature);
        await settled.ExpectAsync(HttpStatusCode.OK, "settle the dashboard's paid order");

        using var response = await fixture.BackOffice.GetAsync("/api/admin/reports/dashboard?compare=true");
        await response.ExpectAsync(HttpStatusCode.OK, "load the sales dashboard");
        var report = await response.JsonAsync();
        var current = report.GetProperty("current");
        Assert.True(current.GetProperty("orders").GetInt32() >= 1);
        Assert.True(current.GetProperty("paidOrders").GetInt32() >= 1);
        Assert.True(current.GetProperty("revenue").GetDecimal() >= 3_000_000m);
        Assert.NotEqual(JsonValueKind.Null, report.GetProperty("previous").ValueKind);
        Assert.True(DateOnly.Parse(report.GetProperty("from").GetString()!)
            <= DateOnly.Parse(report.GetProperty("to").GetString()!));
        Assert.False(string.IsNullOrWhiteSpace(report.GetProperty("currency").GetString()));

        using var csvResponse = await fixture.BackOffice.GetAsync("/api/admin/reports/dashboard.csv");
        await csvResponse.ExpectAsync(HttpStatusCode.OK, "download the sales dashboard CSV");
        Assert.Equal("text/csv", csvResponse.Content.Headers.ContentType?.MediaType);
        var bytes = await csvResponse.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble()), "CSV must start with a UTF-8 BOM.");
        var csv = Encoding.UTF8.GetString(bytes.AsSpan(Encoding.UTF8.GetPreamble().Length));
        Assert.Contains("شاخص", csv);
        Assert.Matches("[۰-۹]", csv);
    }
}
