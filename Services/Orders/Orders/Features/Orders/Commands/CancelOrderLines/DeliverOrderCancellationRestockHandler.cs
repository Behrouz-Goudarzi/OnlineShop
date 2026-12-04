using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Persistence;
using OnlineShop.Shared.Contracts;

namespace OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;

internal enum OrderCancellationRestockDeliveryStatus
{
    Confirmed,
    AlreadyConfirmed,
    Retryable,
    Blocked,
    OperationNotFound
}

internal sealed record OrderCancellationRestockDeliveryResult(Guid OperationId,
    OrderCancellationRestockDeliveryStatus Status);

/// <summary>Delivers an immutable Orders restock intent to Inventory by its persisted operation ID.</summary>
internal sealed class DeliverOrderCancellationRestockHandler(
    DbContextOptions<OrdersDbContext> dbOptions,
    ICancellationRestockService restockService)
{
    private const string RestockReason = "order-partial-cancel";

    internal async Task<OrderCancellationRestockDeliveryResult> HandleAsync(Guid operationId,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(operationId, Guid.Empty);

        OrderCancellationOperation? operation;
        await using (var readDb = new OrdersDbContext(dbOptions))
        {
            operation = await readDb.Set<OrderCancellationOperation>().AsNoTracking()
                .Include(item => item.RestockLines)
                .SingleOrDefaultAsync(item => item.OperationId == operationId, cancellationToken);
        }

        if (operation is null)
            return new OrderCancellationRestockDeliveryResult(operationId,
                OrderCancellationRestockDeliveryStatus.OperationNotFound);
        if (operation.InventoryRestockConfirmedAt is not null)
            return new OrderCancellationRestockDeliveryResult(operationId,
                OrderCancellationRestockDeliveryStatus.AlreadyConfirmed);

        var lines = operation.RestockLines.OrderBy(line => line.ProductId)
            .Select(line => new RestockLine(line.ProductId, line.Quantity)).ToArray();
        var response = await restockService.RegisterAsync(operationId, lines, RestockReason, cancellationToken);
        if (response is null)
            return new OrderCancellationRestockDeliveryResult(operationId,
                OrderCancellationRestockDeliveryStatus.Retryable);

        switch (response.Status)
        {
            case CancellationRestockStatus.OperationConflict:
                return new OrderCancellationRestockDeliveryResult(operationId,
                    OrderCancellationRestockDeliveryStatus.Blocked);
            case CancellationRestockStatus.MissingLocation:
                return new OrderCancellationRestockDeliveryResult(operationId,
                    OrderCancellationRestockDeliveryStatus.Retryable);
            case CancellationRestockStatus.Registered when Matches(lines, response.Lines):
                break;
            case CancellationRestockStatus.Registered:
                return new OrderCancellationRestockDeliveryResult(operationId,
                    OrderCancellationRestockDeliveryStatus.Blocked);
            default:
                return new OrderCancellationRestockDeliveryResult(operationId,
                    OrderCancellationRestockDeliveryStatus.Retryable);
        }

        var confirmedAt = DateTimeOffset.UtcNow;
        await using var writeDb = new OrdersDbContext(dbOptions);
        var updated = await writeDb.Set<OrderCancellationOperation>()
            .Where(item => item.OperationId == operationId && item.InventoryRestockConfirmedAt == null)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.InventoryRestockConfirmedAt, confirmedAt), cancellationToken);
        if (updated == 1)
            return new OrderCancellationRestockDeliveryResult(operationId,
                OrderCancellationRestockDeliveryStatus.Confirmed);

        var state = await writeDb.Set<OrderCancellationOperation>().AsNoTracking()
            .Where(item => item.OperationId == operationId)
            .Select(item => item.InventoryRestockConfirmedAt)
            .SingleOrDefaultAsync(cancellationToken);
        return new OrderCancellationRestockDeliveryResult(operationId,
            state is not null ? OrderCancellationRestockDeliveryStatus.AlreadyConfirmed
                : OrderCancellationRestockDeliveryStatus.OperationNotFound);
    }

    private static bool Matches(IReadOnlyCollection<RestockLine> expected,
        IReadOnlyCollection<CancellationRestockLine> actual) =>
        expected.OrderBy(line => line.ProductId)
            .SequenceEqual(actual.OrderBy(line => line.ProductId)
                .Select(line => new RestockLine(line.ProductId, line.Quantity)));
}
