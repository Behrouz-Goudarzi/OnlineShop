using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;

namespace OnlineShop.Services.Inventory.Domain.Stock;

/// <summary>
/// A time-boxed hold of stock for one order line. The hold reduces the sellable quantity without
/// touching the ledger; the ledger is only written when the order is paid (outbound) or the hold
/// expires (nothing to write, the row simply stops counting).
/// </summary>
internal sealed class StockReservation : Entity<StockReservationId>
{
    private StockReservation(StockReservationId id, Guid orderId, CatalogProductId productId, decimal quantity,
        DateTimeOffset expiresAt, DateTimeOffset createdAt) : base(id)
    {
        if (orderId == Guid.Empty) throw new ArgumentException("A reservation needs an order.", nameof(orderId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "A reservation must hold a positive quantity.");
        OrderId = orderId;
        ProductId = productId;
        Quantity = InventoryQuantity.Positive(quantity);
        ExpiresAt = expiresAt;
        CreatedAt = createdAt;
        Status = ReservationStatus.Active;
    }

    private StockReservation() : base(default) { Quantity = null!; Status = null!; }

    public Guid OrderId { get; }
    public CatalogProductId ProductId { get; }
    public InventoryQuantity Quantity { get; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public ReservationStatus Status { get; private set; }

    public bool IsActive => Status == ReservationStatus.Active;

    public static StockReservation Create(Guid orderId, CatalogProductId productId, decimal quantity,
        DateTimeOffset expiresAt, DateTimeOffset createdAt) =>
        new(StockReservationId.New(), orderId, productId, quantity, expiresAt, createdAt);

    /// <summary>Order was paid: the hold becomes a real outbound movement.</summary>
    public void Consume(DateTimeOffset at)
    {
        if (!IsActive) throw new InvalidOperationException("Only an active reservation can be consumed.");
        Status = ReservationStatus.Consumed;
        ClosedAt = at;
    }

    /// <summary>Cancellation or expiry. Releasing twice is a no-op so retries stay safe.</summary>
    public void Release(DateTimeOffset at)
    {
        if (!IsActive) return;
        Status = ReservationStatus.Released;
        ClosedAt = at;
    }
}
