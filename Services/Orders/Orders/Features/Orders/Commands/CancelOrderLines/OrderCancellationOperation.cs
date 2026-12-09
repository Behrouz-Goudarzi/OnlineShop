using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

namespace OnlineShop.Services.Orders.Features.Orders.Commands.CancelOrderLines;

/// <summary>Orders-owned idempotency receipt and original result for one cancellation intent.</summary>
internal sealed class OrderCancellationOperation
{
    private readonly List<OrderCancellationRestockLine> _restockLines = [];

    private OrderCancellationOperation() { }

    private OrderCancellationOperation(Guid operationId, OrderId orderId, Guid requestKey, Guid initiatedByUserId,
        string fingerprint,
        OrderStatus orderStatus, string orderStatusTitle, decimal canceledAmount, decimal totalCanceledAmount,
        IEnumerable<OrderCancellationRestockLine> restockLines)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(initiatedByUserId, Guid.Empty);
        OperationId = operationId;
        CreatedAt = DateTimeOffset.UtcNow;
        OrderId = orderId;
        RequestKey = requestKey;
        InitiatedByUserId = initiatedByUserId;
        Fingerprint = fingerprint;
        OrderStatus = orderStatus;
        OrderStatusTitle = orderStatusTitle;
        CanceledAmount = canceledAmount;
        TotalCanceledAmount = totalCanceledAmount;
        _restockLines.AddRange(restockLines);
        RestockedLines = _restockLines.Count;
    }

    public Guid OperationId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? NextAttemptAt { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTimeOffset? BlockedAt { get; private set; }
    public OrderId OrderId { get; private set; }
    public Guid RequestKey { get; private set; }
    public Guid? InitiatedByUserId { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public OrderStatus OrderStatus { get; private set; }
    public string OrderStatusTitle { get; private set; } = string.Empty;
    public decimal CanceledAmount { get; private set; }
    public decimal TotalCanceledAmount { get; private set; }
    public int RestockedLines { get; private set; }
    public DateTimeOffset? InventoryRestockConfirmedAt { get; private set; }
    public IReadOnlyCollection<OrderCancellationRestockLine> RestockLines => _restockLines.AsReadOnly();

    internal static OrderCancellationOperation Create(Guid operationId, OrderId orderId, Guid requestKey,
        Guid initiatedByUserId, string fingerprint, OrderStatus orderStatus, string orderStatusTitle, decimal canceledAmount,
        decimal totalCanceledAmount, IEnumerable<OrderCancellationRestockLine> restockLines) =>
        new(operationId, orderId, requestKey, initiatedByUserId, fingerprint, orderStatus, orderStatusTitle, canceledAmount,
            totalCanceledAmount, restockLines);
}

/// <summary>A product quantity waiting for the later Inventory delivery phase.</summary>
internal sealed class OrderCancellationRestockLine
{
    private OrderCancellationRestockLine() { }

    private OrderCancellationRestockLine(Guid operationId, Guid productId, decimal quantity)
    {
        OperationId = operationId;
        ProductId = productId;
        Quantity = quantity;
    }

    public Guid OperationId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    internal static OrderCancellationRestockLine Create(Guid operationId, Guid productId, decimal quantity) =>
        new(operationId, productId, quantity);
}
