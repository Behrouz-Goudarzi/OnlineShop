using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

internal sealed class DatabaseCommandCounter :
    IObserver<DiagnosticListener>, IObserver<KeyValuePair<string, object?>>, IDisposable
{
    private readonly List<IDisposable> _listeners = [];
    private readonly string _database;
    private readonly IDisposable _allListeners;
    private int _count;

    public DatabaseCommandCounter(string database)
    {
        _database = database;
        _allListeners = DiagnosticListener.AllListeners.Subscribe(this);
    }

    public int Count => Volatile.Read(ref _count);

    public void Reset() => Interlocked.Exchange(ref _count, 0);

    public void OnNext(DiagnosticListener listener)
    {
        if (listener.Name == "Microsoft.EntityFrameworkCore")
            lock (_listeners) _listeners.Add(listener.Subscribe(this));
    }

    public void OnNext(KeyValuePair<string, object?> value)
    {
        if (value.Key.EndsWith(".CommandExecuted", StringComparison.Ordinal) &&
            value.Value is CommandEventData eventData &&
            eventData.Command.Connection is { } connection && connection.Database == _database)
            Interlocked.Increment(ref _count);
    }

    public void OnCompleted() { }
    public void OnError(Exception error) { }

    public void Dispose()
    {
        _allListeners.Dispose();
        lock (_listeners)
        {
            foreach (var listener in _listeners) listener.Dispose();
            _listeners.Clear();
        }
    }
}

[Collection(IntegrationCollection.Name)]
public sealed class DashboardReportTests(ApiFixture fixture)
{
    [Fact]
    public async Task Dashboard_roundtrips_are_one_per_aggregate_window_and_one_for_top_products()
    {
        using var counter = new DatabaseCommandCounter(fixture.Factory.InstanceDatabase);
        const string window = "from=2026-01-14&to=2026-01-15";

        using var currentResponse = await fixture.BackOffice.GetAsync(
            $"/api/admin/reports/dashboard?{window}&compare=false");
        await currentResponse.ExpectAsync(HttpStatusCode.OK, "measure the current dashboard window");
        var current = (await currentResponse.JsonAsync()).GetProperty("current");
        foreach (var metric in new[]
                 {
                     "revenue", "orders", "paidOrders", "averageOrderValue", "conversionRate",
                     "pendingPayment", "awaitingShipment", "refunded", "canceled"
                 })
            Assert.True(current.TryGetProperty(metric, out _), $"Missing dashboard KPI {metric}.");
        Assert.Equal(1, counter.Count);

        counter.Reset();
        using var comparisonResponse = await fixture.BackOffice.GetAsync(
            $"/api/admin/reports/dashboard?{window}&compare=true");
        await comparisonResponse.ExpectAsync(HttpStatusCode.OK, "measure dashboard comparison windows");
        Assert.Equal(2, counter.Count);

        counter.Reset();
        using var topProductsResponse = await fixture.BackOffice.GetAsync(
            $"/api/admin/reports/top-products?{window}&take=10");
        await topProductsResponse.ExpectAsync(HttpStatusCode.OK, "measure the top-products report");
        Assert.Equal(1, counter.Count);
    }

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
