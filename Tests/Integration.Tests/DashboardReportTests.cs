using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Identity.Persistence;
using OnlineShop.Shared.Seedwork.Time;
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
        // The report budget measures report data reads, not per-request Identity session validation.
        if (value.Key.EndsWith(".CommandExecuted", StringComparison.Ordinal) &&
            value.Value is CommandEventData eventData &&
            eventData.Context is not IdentityDbContext &&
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
    public async Task Dashboard_status_matrix_counts_non_drafts_paid_family_and_both_canceled_values()
    {
        async Task<(int Orders, int PaidOrders, decimal Revenue, int Canceled, int Refunded, int PendingPayment)>
            ReadCurrentKpisAsync(DateOnly date)
        {
            var value = date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            using var response = await fixture.BackOffice.GetAsync(
                $"/api/admin/reports/dashboard?from={value}&to={value}&compare=false");
            await response.ExpectAsync(HttpStatusCode.OK, "read daily dashboard KPI fixtures");
            var current = (await response.JsonAsync()).GetProperty("current");
            return (current.GetProperty("orders").GetInt32(), current.GetProperty("paidOrders").GetInt32(),
                current.GetProperty("revenue").GetDecimal(), current.GetProperty("canceled").GetInt32(),
                current.GetProperty("refunded").GetInt32(), current.GetProperty("pendingPayment").GetInt32());
        }

        var day = TehranClock.Today(DateTimeOffset.UtcNow);
        var before = await ReadCurrentKpisAsync(day);
        var customer = await TestData.RegisterCustomerAsync(fixture);
        var location = await TestData.CreateLocationAsync(fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(fixture.BackOffice, fixture.Warehouse,
            location, 10_000, stock: 20);
        var delivery = await TestData.CreateDeliveryAsync(fixture.BackOffice, "تهران");
        var fixtureOrders = new List<(Guid Id, int Status)>();

        var draftResponse = await customer.PostJsonAsync("/api/orders", new
        {
            customerName = "OS-183 draft fixture",
            lines = new[] { new { productId = product, quantity = 1 } },
            confirm = false,
            shippingMethodId = delivery.MethodId,
            shippingZoneId = delivery.ZoneId,
            shippingFee = 0
        }, Guid.NewGuid().ToString("N"));
        await draftResponse.ExpectAsync(HttpStatusCode.Created, "create the draft status fixture");
        fixtureOrders.Add(((await draftResponse.JsonAsync()).GetProperty("id").GetGuid(), 1));
        draftResponse.Dispose();

        foreach (var (name, status) in new[]
                 {
                     ("PendingPayment", 2), ("Processing", 3), ("Shipped", 4), ("Delivered", 5),
                     ("Cancelled legacy", 6), ("Paid", 7), ("Expired", 8), ("Canceled", 9),
                     ("Refunded", 10), ("PartiallyShipped", 11), ("DeliveryFailed", 12)
                 })
        {
            var (response, orderId) = await TestData.PlaceOrderAsync(customer, product, 1,
                delivery.ZoneId, delivery.MethodId);
            await response.ExpectAsync(HttpStatusCode.Created, $"create the {name} status fixture");
            response.Dispose();
            fixtureOrders.Add((orderId, status));
        }

        var createdAt = TehranClock.StartOfDayUtc(day).AddHours(12);
        await using (var connection = new SqlConnection(fixture.Factory.InstanceConnectionString))
        {
            await connection.OpenAsync();
            foreach (var (id, status) in fixtureOrders)
            {
                await using var command = new SqlCommand(
                    "UPDATE [Orders].[Orders] SET [Status] = @status, [CreatedAt] = @createdAt WHERE [Id] = @id",
                    connection);
                command.Parameters.AddWithValue("@status", status);
                command.Parameters.AddWithValue("@createdAt", createdAt);
                command.Parameters.AddWithValue("@id", id);
                Assert.Equal(1, await command.ExecuteNonQueryAsync());
            }
        }

        var after = await ReadCurrentKpisAsync(day);
        Assert.Equal(before.Orders + 11, after.Orders);
        Assert.Equal(before.PaidOrders + 5, after.PaidOrders);
        Assert.Equal(before.Revenue + 50_000m, after.Revenue);
        Assert.Equal(before.Canceled + 2, after.Canceled);
        Assert.Equal(before.Refunded + 1, after.Refunded);
        Assert.Equal(before.PendingPayment + 1, after.PendingPayment);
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
