using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Inventory.Domain.Purchasing.Events;

internal sealed record PurchaseReceiptReceivedDomainEvent(PurchaseReceiptId PurchaseReceiptId, SupplierId SupplierId,
    StockLocationId StockLocationId, DateTimeOffset ReceivedAt, DateTimeOffset OccurredOn) : IDomainEvent;
