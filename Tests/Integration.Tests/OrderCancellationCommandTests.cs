using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Integration.Tests.Infrastructure;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Entities;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Seedwork.Errors;
using Xunit;

namespace OnlineShop.Integration.Tests;

public sealed class OrderCancellationCommandTests
{
    private string _connectionString = string.Empty;
    private string _database = string.Empty;

    [LocalDbMigrationFact]
    public async Task Cancellation_command_is_atomic_idempotent_and_keeps_the_original_result()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        using var factory = CreateFreshLocalDbFactory();
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient();

        var orderLine = await CreateProcessingOrderAsync(factory, [(Guid.NewGuid(), 300m, 3m)]);
        var requestKey = Guid.NewGuid();
        var request = new CancelOrderLinesCommand(orderLine.OrderId, requestKey,
            [new CancelOrderLineCommand(orderLine.LineIds[0], 1m)], "short stock", "operator-1");
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => SubmitAsync(factory,
            request with { RequestKey = Guid.Empty }));
        var beforeK1 = await ReadOrderAsync(factory, orderLine.OrderId);
        Assert.Equal(0m, beforeK1.CanceledQuantity);
        Assert.Empty(beforeK1.Operations);

        var releaseConcurrentSubmissions = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<CancelOrderLinesCommandResult> SubmitAfterReleaseAsync()
        {
            await releaseConcurrentSubmissions.Task;
            return await SubmitAsync(factory, request);
        }
        var firstSubmission = SubmitAfterReleaseAsync();
        var concurrentReplay = SubmitAfterReleaseAsync();
        releaseConcurrentSubmissions.SetResult();
        var concurrentResults = await Task.WhenAll(firstSubmission, concurrentReplay)
            .WaitAsync(TimeSpan.FromSeconds(30));

        Assert.All(concurrentResults, result => Assert.Equal(CancelOrderLinesCommandStatus.Applied, result.Status));
        Assert.Equal(concurrentResults[0].OperationId, concurrentResults[1].OperationId);
        Assert.Equal(300m, concurrentResults[0].CanceledAmount);
        Assert.Equal(300m, concurrentResults[0].TotalCanceledAmount);
        Assert.Equal(1, concurrentResults[0].RestockedLines);

        var afterK1 = await ReadOrderAsync(factory, orderLine.OrderId);
        Assert.Equal(1m, afterK1.CanceledQuantity);
        Assert.Equal(1, afterK1.LineCancellationEvents);
        var storedK1 = Assert.Single(afterK1.Operations);
        Assert.Equal(concurrentResults[0].OperationId, storedK1.OperationId);
        var k1PendingLine = Assert.Single(storedK1.RestockLines);
        Assert.Equal(orderLine.ProductIds[0], k1PendingLine.ProductId);
        Assert.Equal(1m, k1PendingLine.Quantity);

        var changedK1 = await SubmitAsync(factory, request with
        {
            Lines = [new CancelOrderLineCommand(orderLine.LineIds[0], 2m)]
        });
        Assert.Equal(CancelOrderLinesCommandStatus.Conflict, changedK1.Status);
        var afterConflict = await ReadOrderAsync(factory, orderLine.OrderId);
        Assert.Equal(1m, afterConflict.CanceledQuantity);
        Assert.Equal(1, afterConflict.LineCancellationEvents);
        var unchangedK1 = Assert.Single(afterConflict.Operations);
        Assert.Single(unchangedK1.RestockLines);
        Assert.Equal(1m, unchangedK1.RestockLines[0].Quantity);

        var key2 = Guid.NewGuid();
        var secondIntent = await SubmitAsync(factory, request with { RequestKey = key2 });
        Assert.Equal(CancelOrderLinesCommandStatus.Applied, secondIntent.Status);
        Assert.NotEqual(concurrentResults[0].OperationId, secondIntent.OperationId);
        Assert.Equal(300m, secondIntent.CanceledAmount);
        Assert.Equal(600m, secondIntent.TotalCanceledAmount);

        var replayK1AfterK2 = await SubmitAsync(factory, request);
        Assert.Equal(CancelOrderLinesCommandStatus.Applied, replayK1AfterK2.Status);
        Assert.Equal(concurrentResults[0].OperationId, replayK1AfterK2.OperationId);
        Assert.Equal(300m, replayK1AfterK2.CanceledAmount);
        Assert.Equal(300m, replayK1AfterK2.TotalCanceledAmount);

        var failedKey = Guid.NewGuid();
        await Assert.ThrowsAsync<DomainException>(() => SubmitAsync(factory, request with
        {
            RequestKey = failedKey,
            Lines = [new CancelOrderLineCommand(orderLine.LineIds[0], 2m)]
        }));
        var afterInvalidNewIntent = await ReadOrderAsync(factory, orderLine.OrderId);
        Assert.Equal(2m, afterInvalidNewIntent.CanceledQuantity);
        Assert.Equal(2, afterInvalidNewIntent.LineCancellationEvents);
        Assert.Equal(2, afterInvalidNewIntent.Operations.Count);

        var beforeInjectedFailure = await ReadOrderAsync(factory, orderLine.OrderId);
        await CreateFailingOperationTriggerAsync();
        try
        {
            await Assert.ThrowsAsync<DbUpdateException>(() => SubmitAsync(factory,
                request with { RequestKey = failedKey }));
        }
        finally
        {
            await DropFailingOperationTriggerAsync();
        }

        var afterInjectedFailure = await ReadOrderAsync(factory, orderLine.OrderId);
        Assert.Equal(beforeInjectedFailure.CanceledQuantity, afterInjectedFailure.CanceledQuantity);
        Assert.Equal(beforeInjectedFailure.LineCancellationEvents, afterInjectedFailure.LineCancellationEvents);
        Assert.Equal(beforeInjectedFailure.Operations.Count, afterInjectedFailure.Operations.Count);
        Assert.Equal(beforeInjectedFailure.Operations.Sum(operation => operation.RestockLines.Count),
            afterInjectedFailure.Operations.Sum(operation => operation.RestockLines.Count));
    }

    [LocalDbMigrationFact]
    public async Task Same_intent_replays_when_lines_are_reordered_and_decimal_scales_differ()
    {
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_SQL")));
        Assert.True(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ONLINESHOP_TEST_DB")));

        using var factory = CreateFreshLocalDbFactory();
        await AssertFreshLocalDatabaseAsync();
        using var host = factory.CreateClient();

        var order = await CreateProcessingOrderAsync(factory,
            [(Guid.NewGuid(), 100m, 3m), (Guid.NewGuid(), 200m, 3m)]);
        var requestKey = Guid.NewGuid();
        var initial = await SubmitAsync(factory, new CancelOrderLinesCommand(order.OrderId, requestKey,
            [new CancelOrderLineCommand(order.LineIds[0], 1m), new CancelOrderLineCommand(order.LineIds[1], 2m)],
            "packing issue", "operator-1"));
        var replay = await SubmitAsync(factory, new CancelOrderLinesCommand(order.OrderId, requestKey,
            [new CancelOrderLineCommand(order.LineIds[1], 2.0m), new CancelOrderLineCommand(order.LineIds[0], 1.0m)],
            "packing issue", "operator-2"));

        Assert.Equal(CancelOrderLinesCommandStatus.Applied, initial.Status);
        Assert.Equal(CancelOrderLinesCommandStatus.Applied, replay.Status);
        Assert.Equal(initial.OperationId, replay.OperationId);
        Assert.Equal(initial.CanceledAmount, replay.CanceledAmount);
        Assert.Equal(initial.TotalCanceledAmount, replay.TotalCanceledAmount);
        var state = await ReadOrderAsync(factory, order.OrderId);
        Assert.Equal(3m, state.CanceledQuantity);
        Assert.Equal(2, state.LineCancellationEvents);
        var operation = Assert.Single(state.Operations);
        Assert.Equal(2, operation.RestockLines.Count);
        Assert.Equal(1m, operation.RestockLines.Single(line => line.ProductId == order.ProductIds[0]).Quantity);
        Assert.Equal(2m, operation.RestockLines.Single(line => line.ProductId == order.ProductIds[1]).Quantity);
    }

    private TestApiFactory CreateFreshLocalDbFactory()
    {
        _database = $"OnlineShopTests_{Guid.NewGuid():N}";
        var factory = new TestApiFactory(_database);
        _connectionString = factory.InstanceConnectionString;
        return factory;
    }

    private async Task AssertFreshLocalDatabaseAsync()
    {
        Assert.Matches("^OnlineShopTests_[0-9a-f]{32}$", _database);
        var masterConnection = new SqlConnectionStringBuilder(_connectionString) { InitialCatalog = "master" };
        Assert.Contains("(localdb)\\MSSQLLocalDB", masterConnection.DataSource, StringComparison.OrdinalIgnoreCase);
        await using var connection = new SqlConnection(masterConnection.ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand("SELECT DB_ID(@database)", connection);
        command.Parameters.AddWithValue("@database", _database);
        var databaseId = await command.ExecuteScalarAsync();
        Assert.True(databaseId is null or DBNull,
            $"Refusing to migrate non-fresh LocalDB database '{_database}'.");
    }

    private static async Task<SeededOrder> CreateProcessingOrderAsync(TestApiFactory factory,
        IReadOnlyList<(Guid ProductId, decimal UnitPrice, decimal Quantity)> lines)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var order = Order.Create("Cancellation test order");
        foreach (var line in lines)
            order.AddLine(CatalogProductId.From(line.ProductId), $"Product {line.ProductId:N}",
                line.UnitPrice, line.Quantity);
        order.BeginPayment(DateTimeOffset.UtcNow.AddMinutes(20));
        order.MarkPaid("test-payment");
        order.ChangeStatus(OrderStatus.Processing, "test-operator");
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return new SeededOrder(order.Id.Value, order.Lines.Select(line => line.Id.Value).ToArray(),
            order.Lines.Select(line => line.ProductId.Value).ToArray());
    }

    private static async Task<CancelOrderLinesCommandResult> SubmitAsync(TestApiFactory factory,
        CancelOrderLinesCommand command)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        return await new CancelOrderLinesCommandHandler(db).HandleAsync(command);
    }

    private static async Task<OrderCancellationSnapshot> ReadOrderAsync(TestApiFactory factory, Guid orderId)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
        var typedOrderId = OrderId.From(orderId);
        var order = await db.Orders.AsNoTracking().Include(item => item.Lines).Include(item => item.Timeline)
            .SingleAsync(item => item.Id == typedOrderId);
        var operations = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .Include(operation => operation.RestockLines)
            .Where(operation => operation.OrderId == typedOrderId)
            .OrderBy(operation => operation.RequestKey)
            .Select(operation => new CancellationOperationSnapshot(operation.OperationId, operation.RequestKey,
                operation.CanceledAmount, operation.TotalCanceledAmount,
                operation.RestockLines.Select(line => new PendingRestockSnapshot(line.ProductId, line.Quantity)).ToArray()))
            .ToListAsync();
        return new OrderCancellationSnapshot(order.Lines.Sum(line => line.CanceledQuantity),
            order.Timeline.Count(entry => entry.Kind == OrderTimelineKind.LineCanceled), operations);
    }

    private Task<int> CreateFailingOperationTriggerAsync() => ExecuteSqlAsync(
        "CREATE TRIGGER [Orders].[TR_OrderCancellationTestFail] ON [Orders].[OrderCancellationOperations] AFTER INSERT AS BEGIN THROW 51004, 'Injected pre-commit cancellation failure.', 1; END");

    private Task<int> DropFailingOperationTriggerAsync() => ExecuteSqlAsync(
        "DROP TRIGGER [Orders].[TR_OrderCancellationTestFail]");

    private async Task<int> ExecuteSqlAsync(string sql)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

    private sealed record SeededOrder(Guid OrderId, IReadOnlyList<Guid> LineIds, IReadOnlyList<Guid> ProductIds);
    private sealed record PendingRestockSnapshot(Guid ProductId, decimal Quantity);
    private sealed record CancellationOperationSnapshot(Guid OperationId, Guid RequestKey, decimal CanceledAmount,
        decimal TotalCanceledAmount, IReadOnlyList<PendingRestockSnapshot> RestockLines);
    private sealed record OrderCancellationSnapshot(decimal CanceledQuantity, int LineCancellationEvents,
        IReadOnlyList<CancellationOperationSnapshot> Operations);
}
