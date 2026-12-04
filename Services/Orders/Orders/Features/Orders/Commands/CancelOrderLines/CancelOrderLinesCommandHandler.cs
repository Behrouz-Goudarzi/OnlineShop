using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;
using OnlineShop.Services.Orders.Persistence;

namespace OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;

internal sealed record CancelOrderLineCommand(Guid OrderLineId, decimal Quantity);

internal sealed record CancelOrderLinesCommand(Guid OrderId, Guid RequestKey,
    IReadOnlyList<CancelOrderLineCommand> Lines, string? Reason, string Actor, Guid InitiatedByUserId);

internal enum CancelOrderLinesCommandStatus
{
    Applied,
    Conflict,
    OrderNotFound
}

internal sealed record CancelOrderLinesCommandResult(CancelOrderLinesCommandStatus Status, Guid? OperationId,
    Guid OrderId, OrderStatus? OrderStatus, string? OrderStatusTitle, decimal CanceledAmount,
    decimal TotalCanceledAmount, int RestockedLines);

/// <summary>
/// Records an operator cancellation intent and its pending Inventory work as one Orders-local commit.
/// This command is intentionally internal and has no production caller until a later phase.
/// </summary>
internal sealed class CancelOrderLinesCommandHandler(DbContextOptions<OrdersDbContext> dbOptions)
{
    private const decimal MaxPersistedQuantity = 99999999999999.9999m;

    internal async Task<CancelOrderLinesCommandResult> HandleAsync(CancelOrderLinesCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfEqual(command.OrderId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(command.RequestKey, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(command.InitiatedByUserId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(command.Lines);

        await using var db = new OrdersDbContext(dbOptions);

        var reason = string.IsNullOrWhiteSpace(command.Reason) ? string.Empty : command.Reason.Trim();
        var fingerprint = Fingerprint(reason, command.Lines);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await AcquireOrderLockAsync(db, command.OrderId, cancellationToken);

        var orderId = OrderId.From(command.OrderId);
        var existing = await db.Set<OrderCancellationOperation>().AsNoTracking()
            .SingleOrDefaultAsync(operation => operation.OrderId == orderId
                && operation.RequestKey == command.RequestKey, cancellationToken);
        if (existing is not null)
        {
            await transaction.CommitAsync(cancellationToken);
            return existing.Fingerprint == fingerprint
                ? ResultFrom(existing)
                : new CancelOrderLinesCommandResult(CancelOrderLinesCommandStatus.Conflict, null,
                    command.OrderId, null, null, 0, 0, 0);
        }

        ValidateLines(command.Lines);
        if (command.Lines.Count == 0)
            throw new ArgumentException("At least one order line is required.", nameof(command));

        var order = await db.Orders.Include(item => item.Lines).Include(item => item.Timeline)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken);
        if (order is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return new CancelOrderLinesCommandResult(CancelOrderLinesCommandStatus.OrderNotFound, null,
                command.OrderId, null, null, 0, 0, 0);
        }

        var canceledAmountBefore = order.CanceledLinesAmount;
        var canceledQuantitiesBefore = order.Lines.ToDictionary(line => line.Id.Value,
            line => line.CanceledQuantity);
        foreach (var line in command.Lines)
            order.CancelLine(line.OrderLineId, line.Quantity, command.Actor, reason);

        var restockDeltas = order.Lines
            .Select(line => new
            {
                ProductId = line.ProductId.Value,
                Quantity = line.CanceledQuantity - canceledQuantitiesBefore.GetValueOrDefault(line.Id.Value)
            })
            .Where(line => line.Quantity > 0)
            .GroupBy(line => line.ProductId)
            .OrderBy(group => group.Key)
            .Select(group => new { ProductId = group.Key, Quantity = group.Sum(line => line.Quantity) })
            .ToArray();

        var operationId = Guid.NewGuid();
        var operationLines = restockDeltas.Select(line => OrderCancellationRestockLine.Create(operationId,
            line.ProductId, line.Quantity)).ToArray();
        var result = new CancelOrderLinesCommandResult(CancelOrderLinesCommandStatus.Applied, operationId,
            order.Id.Value, order.Status, OrderStatusMachine.Label(order.Status),
            order.CanceledLinesAmount - canceledAmountBefore, order.CanceledLinesAmount, operationLines.Length);
        var operation = OrderCancellationOperation.Create(operationId, orderId, command.RequestKey,
            command.InitiatedByUserId, fingerprint, order.Status, OrderStatusMachine.Label(order.Status), result.CanceledAmount,
            result.TotalCanceledAmount, operationLines);

        db.Set<OrderCancellationOperation>().Add(operation);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private static async Task AcquireOrderLockAsync(OrdersDbContext db, Guid orderId,
        CancellationToken cancellationToken)
    {
        var resource = $"orders.cancel-lines.{orderId:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            DECLARE @result int;
            EXEC @result = sp_getapplock @Resource = {resource}, @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 15000;
            IF @result < 0
            BEGIN
                DECLARE @message nvarchar(400) = CONCAT(N'Could not take the Orders cancellation lock (code ', @result, N').');
                THROW 51003, @message, 1;
            END
            """, cancellationToken);
    }

    private static void ValidateLines(IReadOnlyList<CancelOrderLineCommand> lines)
    {
        if (lines.Any(line => line.OrderLineId == Guid.Empty || line.Quantity <= 0
                              || line.Quantity > MaxPersistedQuantity
                              || decimal.Round(line.Quantity, 4) != line.Quantity))
            throw new ArgumentException("Cancellation lines require an ID and positive quantities with at most four decimals.", nameof(lines));
    }

    private static string Fingerprint(string reason, IReadOnlyList<CancelOrderLineCommand> lines)
    {
        using var canonical = new MemoryStream();
        using (var writer = new BinaryWriter(canonical, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(reason);
            writer.Write(lines.Count);
            foreach (var line in lines.OrderBy(item => item.OrderLineId)
                         .ThenBy(item => item.Quantity))
            {
                writer.Write(line.OrderLineId.ToByteArray());
                writer.Write(line.Quantity.ToString("G29", CultureInfo.InvariantCulture));
            }
        }
        return Convert.ToHexString(SHA256.HashData(canonical.ToArray()));
    }

    private static CancelOrderLinesCommandResult ResultFrom(OrderCancellationOperation operation) =>
        new(CancelOrderLinesCommandStatus.Applied, operation.OperationId, operation.OrderId.Value,
            operation.OrderStatus, operation.OrderStatusTitle, operation.CanceledAmount,
            operation.TotalCanceledAmount, operation.RestockedLines);
}
