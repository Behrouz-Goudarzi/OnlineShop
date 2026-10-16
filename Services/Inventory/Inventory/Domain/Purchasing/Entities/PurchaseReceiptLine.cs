using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;

namespace OnlineShop.Services.Inventory.Domain.Purchasing.Entities;

internal sealed class PurchaseReceiptLine : Entity<Guid>
{
    private PurchaseReceiptLine(Guid id, CatalogProductId productId, InventoryQuantity quantity, Money unitCost) : base(id)
    { ProductId = productId; Quantity = quantity; UnitCost = unitCost; }
    private PurchaseReceiptLine() : base(Guid.Empty) { Quantity = null!; UnitCost = null!; }
    public CatalogProductId ProductId { get; }
    public InventoryQuantity Quantity { get; }
    public Money UnitCost { get; }
    public Money LineCost => UnitCost.Multiply(Quantity.Value);
    internal static PurchaseReceiptLine Create(CatalogProductId productId, InventoryQuantity quantity, Money unitCost) => new(Guid.NewGuid(), productId, quantity, unitCost);
}
