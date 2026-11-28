using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Transfers.Enumerations;

namespace OnlineShop.Services.Inventory.Domain.Transfers;

/// <summary>
/// Moves stock between two locations. The state machine is the guard:
/// Requested → InTransit → PartiallyReceived → Received, and Requested/InTransit → Cancelled.
/// Goods leave the source when the transfer ships and enter the destination per received line, so
/// the ledger always shows where the goods are.
/// </summary>
internal sealed class StockTransfer : AggregateRoot<StockTransferId>
{
    private readonly List<StockTransferLine> _lines = [];

    private StockTransfer(StockTransferId id, StockLocationId from, StockLocationId to, string note,
        DateTimeOffset requestedAt) : base(id)
    {
        if (from.IsEmpty || to.IsEmpty) throw new ArgumentException("Both locations are required.");
        if (from == to) throw new ArgumentException("A transfer needs two different locations.");
        FromLocationId = from;
        ToLocationId = to;
        Note = note?.Trim() ?? string.Empty;
        RequestedAt = requestedAt;
        Status = StockTransferStatus.Requested;
    }

    private StockTransfer() : base(default) { Note = string.Empty; }

    public StockLocationId FromLocationId { get; }
    public StockLocationId ToLocationId { get; }
    public string Note { get; private set; }
    public StockTransferStatus Status { get; private set; }
    public DateTimeOffset RequestedAt { get; }
    public DateTimeOffset? ShippedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public IReadOnlyList<StockTransferLine> Lines => _lines;

    public static StockTransfer Request(StockLocationId from, StockLocationId to, string? note) =>
        new(StockTransferId.New(), from, to, note ?? string.Empty, DateTimeOffset.UtcNow);

    public void AddLine(CatalogProductId productId, decimal quantity)
    {
        if (Status != StockTransferStatus.Requested)
            throw new InvalidOperationException("Lines can only be added before the transfer ships.");
        if (_lines.Any(line => line.ProductId == productId))
            throw new InvalidOperationException("A product can only appear once in a transfer.");
        _lines.Add(StockTransferLine.Create(productId, quantity));
    }

    public void Ship(DateTimeOffset at)
    {
        EnsureStatus(StockTransferStatus.Requested, StockTransferStatus.InTransit);
        if (_lines.Count == 0) throw new InvalidOperationException("A transfer must contain at least one line.");
        Status = StockTransferStatus.InTransit;
        ShippedAt = at;
    }

    /// <summary>
    /// Records what arrived. A short delivery leaves the transfer <see cref="StockTransferStatus.PartiallyReceived"/>
    /// so the missing goods stay visible instead of being written off silently.
    /// </summary>
    public void Receive(IReadOnlyCollection<(Guid ProductId, decimal Quantity)> receipts, DateTimeOffset at)
    {
        if (Status is not (StockTransferStatus.InTransit or StockTransferStatus.PartiallyReceived))
            throw new InvalidOperationException("Only a shipped transfer can receive goods.");
        if (receipts.Count == 0) throw new ArgumentException("A receipt needs at least one line.", nameof(receipts));

        foreach (var (productId, quantity) in receipts)
        {
            var line = _lines.FirstOrDefault(candidate => candidate.ProductId.Value == productId)
                ?? throw new ArgumentException("The product is not part of this transfer.", nameof(receipts));
            line.Receive(quantity);
        }

        Status = _lines.All(line => line.IsFullyReceived)
            ? StockTransferStatus.Received
            : StockTransferStatus.PartiallyReceived;
        if (Status == StockTransferStatus.Received) CompletedAt = at;
    }

    public void Cancel()
    {
        // A partly received transfer may still be cancelled: whatever has not arrived goes back to the
        // source, which is exactly what the cancel handler books.
        if (Status is not (StockTransferStatus.Requested or StockTransferStatus.InTransit
            or StockTransferStatus.PartiallyReceived))
            throw new InvalidOperationException("Only a transfer that has not fully arrived can be cancelled.");
        Status = StockTransferStatus.Cancelled;
        CompletedAt = DateTimeOffset.UtcNow;
    }

    private void EnsureStatus(StockTransferStatus from, StockTransferStatus to)
    {
        if (Status != from)
            throw new InvalidOperationException($"A transfer cannot move from {Status} to {to}.");
    }
}
