using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Engagement.Domain.StronglyTypeds;

internal readonly record struct FavoriteId(Guid Value) : IStronglyTypedId<Guid>
{
    public static FavoriteId New() => new(Guid.NewGuid());
}
internal readonly record struct CommentId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CommentId New() => new(Guid.NewGuid());
}
internal readonly record struct ContactMessageId(Guid Value) : IStronglyTypedId<Guid>
{
    public static ContactMessageId New() => new(Guid.NewGuid());
}
internal readonly record struct CustomerId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CustomerId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Customer ID is required.", nameof(value)) : new(value);
}
internal readonly record struct CatalogProductId(Guid Value) : IStronglyTypedId<Guid>
{
    public static CatalogProductId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Product ID is required.", nameof(value)) : new(value);
}
