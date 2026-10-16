using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Cart.Domain.Carts.StronglyTypeds;

internal readonly record struct CartId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CartId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Cart ID is required.", nameof(value)) : new(value);
}

internal readonly record struct CartLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CartLineId New() => new(Guid.NewGuid());
}

internal readonly record struct CatalogProductId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CatalogProductId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Product ID is required.", nameof(value)) : new(value);
}
