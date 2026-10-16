using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;
using OnlineShop.Services.Inventory.Domain.Stock.Enumerations;

namespace OnlineShop.Services.Inventory.Domain.Stock;

/// <summary>Immutable inventory ledger row. Positive quantity enters stock; negative quantity leaves stock.</summary>
internal sealed class StockLedgerEntry : Entity<StockLedgerEntryId>
{
    private StockLedgerEntry(StockLedgerEntryId id, CatalogProductId productId, StockLocationId locationId,
        decimal signedQuantity, StockMovementKind kind, DateTimeOffset occurredAt, string reference) : base(id)
    {
        if (productId.IsEmpty || locationId.IsEmpty) throw new ArgumentException("Product and stock location are required.");
        if (signedQuantity == 0) throw new ArgumentOutOfRangeException(nameof(signedQuantity));
        ProductId = productId; LocationId = locationId; Quantity = InventoryQuantity.Positive(Math.Abs(signedQuantity));
        IsInbound = signedQuantity > 0; Kind = kind; OccurredAt = occurredAt; Reference = reference.Trim();
    }
    private StockLedgerEntry() : base(default) { Quantity = null!; Kind = null!; Reference = string.Empty; }
    public CatalogProductId ProductId { get; }
    public StockLocationId LocationId { get; }
    public InventoryQuantity Quantity { get; }
    public bool IsInbound { get; }
    public StockMovementKind Kind { get; }
    public DateTimeOffset OccurredAt { get; }
    public string Reference { get; }
    public decimal SignedQuantity => IsInbound ? Quantity.Value : -Quantity.Value;
    public static StockLedgerEntry Record(CatalogProductId productId, StockLocationId locationId, decimal signedQuantity, StockMovementKind kind, DateTimeOffset occurredAt, string reference) => new(StockLedgerEntryId.New(), productId, locationId, signedQuantity, kind ?? throw new ArgumentNullException(nameof(kind)), occurredAt, reference);
}
