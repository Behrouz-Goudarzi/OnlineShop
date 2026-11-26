using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

internal readonly record struct PaymentTransactionId(Guid Value) : IStronglyTypedId<Guid>
{
    public static PaymentTransactionId New() => new(Guid.NewGuid());
    public static PaymentTransactionId From(Guid value) => value == Guid.Empty
        ? throw new ArgumentException("Payment transaction ID is required.", nameof(value))
        : new(value);
}
