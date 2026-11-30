using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;

internal readonly record struct CatalogProductId(Guid Value) : IStronglyTypedId<Guid>
{
    public bool IsEmpty => Value == Guid.Empty;
    public static CatalogProductId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Catalog product ID is required.", nameof(value)) : new(value);
}
internal readonly record struct StockLocationId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StockLocationId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
}
internal readonly record struct SupplierId(Guid Value) : IStronglyTypedId<Guid>
{
    public static SupplierId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
}
internal readonly record struct PurchaseReceiptId(Guid Value) : IStronglyTypedId<Guid>
{
    public static PurchaseReceiptId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
}
internal readonly record struct StockLedgerEntryId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StockLedgerEntryId New() => new(Guid.NewGuid());
}
internal readonly record struct StocktakeId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StocktakeId New() => new(Guid.NewGuid());
}
internal readonly record struct StocktakeLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StocktakeLineId New() => new(Guid.NewGuid());
}

internal readonly record struct StockReservationId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StockReservationId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
}

internal readonly record struct StockTransferId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StockTransferId New() => new(Guid.NewGuid());
    public bool IsEmpty => Value == Guid.Empty;
}

internal readonly record struct StockTransferLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static StockTransferLineId New() => new(Guid.NewGuid());
}

internal readonly record struct OutboxMessageId(Guid Value) : IStronglyTypedId<Guid>
{
    public static OutboxMessageId New() => new(Guid.NewGuid());
}

internal readonly record struct BackInStockSubscriptionId(Guid Value) : IStronglyTypedId<Guid>
{
    public static BackInStockSubscriptionId New() => new(Guid.NewGuid());
}
