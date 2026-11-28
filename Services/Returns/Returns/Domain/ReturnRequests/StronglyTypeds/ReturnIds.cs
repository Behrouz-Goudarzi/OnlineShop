using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Returns.Domain.ReturnRequests.StronglyTypeds;

public readonly record struct ReturnRequestId(Guid Value) : IStronglyTypedId<Guid>
{
    public static ReturnRequestId New() => new(Guid.NewGuid());
    public static ReturnRequestId From(Guid value) => new(value);
    public static ReturnRequestId Empty => new(Guid.Empty);
    public bool IsEmpty => Value == Guid.Empty;
}

public readonly record struct ReturnLineId(Guid Value) : IStronglyTypedId<Guid>
{
    public static ReturnLineId New() => new(Guid.NewGuid());
    public static ReturnLineId From(Guid value) => new(value);
    public static ReturnLineId Empty => new(Guid.Empty);
    public bool IsEmpty => Value == Guid.Empty;
}
