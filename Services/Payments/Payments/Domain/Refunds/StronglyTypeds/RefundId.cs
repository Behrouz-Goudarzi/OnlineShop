using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Payments.Domain.Refunds.StronglyTypeds;

internal readonly record struct RefundId(Guid Value) : IStronglyTypedId<Guid>
{
    public static RefundId New() => new(Guid.NewGuid());
    public static RefundId From(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Refund ID is required.", nameof(value))
        : new(value);
}
