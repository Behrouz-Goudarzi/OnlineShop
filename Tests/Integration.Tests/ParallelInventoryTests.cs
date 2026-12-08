using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// §13.5: many buyers, one unit. The shop must never oversell, so exactly one order may hold the
/// last unit and the ledger must still show one unit on the shelf (D-17). The scenario runs three
/// times with a fresh product each time, because a race that happens once in three runs is still a
/// race.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class ParallelInventoryTests
{
    private const int Buyers = 24;
    private const int Repetitions = 3;

    private readonly ApiFixture _fixture;

    public ParallelInventoryTests(ApiFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task The_last_unit_is_sold_to_exactly_one_buyer()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var buyers = new List<Session>();
        for (var i = 0; i < Buyers; i++)
            buyers.Add(await TestData.RegisterCustomerAsync(_fixture));

        for (var run = 1; run <= Repetitions; run++)
        {
            var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
                location, 1_000_000, stock: 1);
            var attempts = buyers.Select(buyer =>
                TestData.PlaceOrderAsync(buyer, product, 1, delivery.ZoneId, delivery.MethodId)).ToArray();
            var results = await Task.WhenAll(attempts);

            var accepted = results.Where(result => result.Response.StatusCode == HttpStatusCode.Created).ToArray();
            var refused = results.Where(result => result.Response.StatusCode != HttpStatusCode.Created).ToArray();

            Assert.True(accepted.Length == 1,
                $"run {run}: exactly one buyer may win the last unit, {accepted.Length} won. " +
                $"Statuses: {string.Join(", ", results.Select(r => (int)r.Response.StatusCode))}");
            Assert.All(refused, result => Assert.Equal(HttpStatusCode.Conflict, result.Response.StatusCode));

            var onHand = await Sql.OnHandAsync(product);
            var reserved = await Sql.ReservedAsync(product);
            Assert.Equal(1m, onHand);
            Assert.Equal(1m, reserved);

            // The losing orders must not have left a hold or a line behind.
            var holds = await Sql.CountAsync(
                "SELECT COUNT(*) FROM [Inventory].[StockReservations] WHERE [ProductId] = @product",
                ("@product", product));
            Assert.Equal(1L, holds);
        }
    }

    [Fact]
    public async Task Stock_that_is_already_reserved_cannot_be_sold_again()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 2);

        // Two buyers take one unit each; both should win because there were two units.
        var first = await TestData.RegisterCustomerAsync(_fixture);
        var second = await TestData.RegisterCustomerAsync(_fixture);
        var wins = await Task.WhenAll(
            TestData.PlaceOrderAsync(first, product, 1, delivery.ZoneId, delivery.MethodId),
            TestData.PlaceOrderAsync(second, product, 1, delivery.ZoneId, delivery.MethodId));
        Assert.All(wins, win => Assert.Equal(HttpStatusCode.Created, win.Response.StatusCode));
        Assert.Equal(2m, await Sql.ReservedAsync(product));

        // A third buyer asking for one unit must be refused: both units are spoken for.
        var third = await TestData.RegisterCustomerAsync(_fixture);
        var (late, _) = await TestData.PlaceOrderAsync(third, product, 1, delivery.ZoneId, delivery.MethodId);
        Assert.Equal(HttpStatusCode.Conflict, late.StatusCode);
        Assert.Equal(2m, await Sql.ReservedAsync(product));
    }

    [Fact]
    public async Task Inactive_location_rejects_adjustment_and_stocktake_without_mutating_stock()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            location, 1_000_000, stock: 5);

        Assert.Equal(1, await Sql.StatementAsync(
            "UPDATE [Inventory].[StockLocations] SET [IsActive] = 0 WHERE [Id] = @location",
            ("@location", location)));

        var ledgerRowsBefore = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [LocationId] = @location",
            ("@product", product), ("@location", location));
        var stocktakesBefore = await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[Stocktakes] WHERE [LocationId] = @location",
            ("@location", location));

        var adjustment = await _fixture.Warehouse.PostJsonAsync("/api/inventory/adjustments",
            new { productId = product, locationId = location, quantity = 1, reason = "Inactive location probe" });
        var stocktake = await _fixture.Warehouse.PostJsonAsync("/api/inventory/stocktakes", new
        {
            locationId = location,
            reference = "Inactive location probe",
            counts = new[] { new { productId = product, countedQuantity = 4m } }
        });

        Assert.True((int)adjustment.StatusCode is >= 400 and < 500
            && (int)stocktake.StatusCode is >= 400 and < 500,
            $"Inactive-location operations must return client errors; adjustment={(int)adjustment.StatusCode}, stocktake={(int)stocktake.StatusCode}.");
        Assert.Equal(5m, await Sql.OnHandAsync(product));
        Assert.Equal(ledgerRowsBefore, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [LocationId] = @location",
            ("@product", product), ("@location", location)));
        Assert.Equal(stocktakesBefore, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[Stocktakes] WHERE [LocationId] = @location",
            ("@location", location)));
    }

    [Fact]
    public async Task An_admin_adjustment_cannot_hide_a_reservation()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var delivery = await TestData.CreateDeliveryAsync(_fixture.BackOffice, "تهران");
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse, location,
            1_000_000, stock: 5);

        var buyer = await TestData.RegisterCustomerAsync(_fixture);
        var (placed, _) = await TestData.PlaceOrderAsync(buyer, product, 3, delivery.ZoneId, delivery.MethodId);
        await placed.ExpectAsync(HttpStatusCode.Created, "reserve three of five units");

        // The shelf drops to one while three are held: the correction applies, and the admin is told
        // which orders are now at risk instead of the reservation silently disappearing.
        var adjust = await _fixture.Warehouse.PostJsonAsync("/api/inventory/adjustments",
            new { productId = product, locationId = location, quantity = -4, reason = "انبارگردانی" });
        await adjust.ExpectAsync(HttpStatusCode.OK, "adjust the shelf below the reserved amount");
        var body = await adjust.JsonAsync();
        Assert.False(body.GetProperty("warning").ValueKind == System.Text.Json.JsonValueKind.Null);
        Assert.Equal(1, body.GetProperty("affectedReservations").GetArrayLength());

        Assert.Equal(1m, await Sql.OnHandAsync(product));
        Assert.Equal(3m, await Sql.ReservedAsync(product));
    }

    [Fact]
    public async Task A_stocktake_records_the_system_count_and_posts_its_difference()
    {
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            location, 1_000_000, stock: 5);

        var response = await _fixture.Warehouse.PostJsonAsync("/api/inventory/stocktakes", new
        {
            locationId = location,
            reference = "شمارش قفسه A",
            counts = new[] { new { productId = product, countedQuantity = 3m } }
        });
        await response.ExpectAsync(HttpStatusCode.Created, "record a stocktake");
        var body = await response.JsonAsync();
        var line = body.GetProperty("lines")[0];
        Assert.Equal(5m, line.GetProperty("systemQuantity").GetDecimal());
        Assert.Equal(3m, line.GetProperty("countedQuantity").GetDecimal());
        Assert.Equal(-2m, line.GetProperty("difference").GetDecimal());
        Assert.Equal(3m, await Sql.OnHandAsync(product));

        var history = await _fixture.Warehouse.GetAsync("/api/inventory/stocktakes");
        await history.ExpectAsync(HttpStatusCode.OK, "list stocktakes");
        Assert.Contains((await history.JsonAsync()).EnumerateArray(), item => item.GetProperty("id").GetGuid() == body.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task Concurrent_adjustments_are_all_recorded_and_match_the_balance_projection()
    {
        const int adjustmentsCount = 12;
        var location = await TestData.CreateLocationAsync(_fixture.Warehouse);
        var product = await TestData.CreateSellableProductAsync(_fixture.BackOffice, _fixture.Warehouse,
            location, 1_000_000, stock: 10);
        var reasonPrefix = $"OS171 concurrent adjustment {Guid.NewGuid():N}";
        var before = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM(CASE WHEN [IsInbound] = 1 THEN [Quantity] ELSE -[Quantity] END), 0) " +
            "FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [LocationId] = @location",
            ("@product", product), ("@location", location));

        var requests = Enumerable.Range(0, adjustmentsCount).Select(index =>
            _fixture.Warehouse.PostJsonAsync("/api/inventory/adjustments", new
            {
                productId = product,
                locationId = location,
                quantity = 1m,
                reason = $"{reasonPrefix}-{index}"
            })).ToArray();
        var responses = await Task.WhenAll(requests);

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.Equal(adjustmentsCount, await Sql.CountAsync(
            "SELECT COUNT(*) FROM [Inventory].[StockLedgerEntries] " +
            "WHERE [ProductId] = @product AND [LocationId] = @location AND [Reference] LIKE @reasonPrefix",
            ("@product", product), ("@location", location), ("@reasonPrefix", reasonPrefix + "-%")));

        var ledgerBalance = await Sql.ScalarAsync(
            "SELECT COALESCE(SUM(CASE WHEN [IsInbound] = 1 THEN [Quantity] ELSE -[Quantity] END), 0) " +
            "FROM [Inventory].[StockLedgerEntries] WHERE [ProductId] = @product AND [LocationId] = @location",
            ("@product", product), ("@location", location));
        using var balances = await _fixture.Warehouse.GetAsync("/api/inventory/balances");
        await balances.ExpectAsync(HttpStatusCode.OK, "read balances after concurrent adjustments");
        var projectedBalance = (await balances.JsonAsync()).EnumerateArray().Single(item =>
            item.GetProperty("productId").GetGuid() == product
            && item.GetProperty("locationId").GetGuid() == location).GetProperty("quantity").GetDecimal();

        Assert.Equal(before + adjustmentsCount, ledgerBalance);
        Assert.Equal(ledgerBalance, projectedBalance);
    }
}
