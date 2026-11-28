using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Orders.Domain.Orders.StronglyTypeds;

internal readonly record struct OrderId(Guid Value) : IStronglyTypedId<Guid>
{
    public static OrderId New() => new(Guid.NewGuid());
    public static OrderId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Order ID is required.", nameof(value)) : new(value);
}

internal readonly record struct OrderLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static OrderLineId New() => new(Guid.NewGuid());
}

internal readonly record struct CatalogProductId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CatalogProductId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Product ID is required.", nameof(value)) : new(value);
}

internal readonly record struct OrderTimelineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static OrderTimelineId New() => new(Guid.NewGuid());
}

internal readonly record struct OrderNoteId(Guid Value) : IStronglyTypedId<Guid>
{
    public static OrderNoteId New() => new(Guid.NewGuid());
}

internal readonly record struct PaymentChannelId(Guid Value) : IStronglyTypedId<Guid>
{
    public static PaymentChannelId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Payment channel ID is required.", nameof(value)) : new(value);
}
