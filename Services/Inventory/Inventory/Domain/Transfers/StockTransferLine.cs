using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;

namespace OnlineShop.Services.Inventory.Domain.Transfers;

/// <summary>One product in a transfer, with how much was sent and how much has arrived so far.</summary>
internal sealed class StockTransferLine : Entity<StockTransferLineId>
{
    private StockTransferLine(StockTransferLineId id, CatalogProductId productId, decimal requestedQuantity) : base(id)
    {
        if (productId.IsEmpty) throw new ArgumentException("A transfer line needs a product.", nameof(productId));
        if (requestedQuantity <= 0) throw new ArgumentOutOfRangeException(nameof(requestedQuantity), "A transfer line must move a positive quantity.");
        ProductId = productId;
        RequestedQuantity = InventoryQuantity.Positive(requestedQuantity);
    }

    private StockTransferLine() : base(default) { RequestedQuantity = null!; }

    public CatalogProductId ProductId { get; }
    public InventoryQuantity RequestedQuantity { get; }
    public decimal ReceivedQuantity { get; private set; }

    public decimal Outstanding => RequestedQuantity.Value - ReceivedQuantity;
    public bool IsFullyReceived => Outstanding <= 0;

    internal static StockTransferLine Create(CatalogProductId productId, decimal quantity) =>
        new(StockTransferLineId.New(), productId, quantity);

    /// <summary>Records an arrival. Never accepts more than is still outstanding.</summary>
    internal void Receive(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "A receipt must be positive.");
        if (quantity > Outstanding)
            throw new ArgumentOutOfRangeException(nameof(quantity),
                $"Cannot receive {quantity} when only {Outstanding} is outstanding.");
        ReceivedQuantity += quantity;
    }
}
