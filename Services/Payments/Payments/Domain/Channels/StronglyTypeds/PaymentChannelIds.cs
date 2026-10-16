using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Payments.Domain.Channels.StronglyTypeds;

internal readonly record struct PaymentChannelId(Guid Value) : IStronglyTypedId<Guid>
{
    public static PaymentChannelId New() => new(Guid.NewGuid());
    public static PaymentChannelId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Payment channel ID is required.", nameof(value)) : new(value);
}

internal readonly record struct AccountingAccountId(Guid Value) : IStronglyTypedId<Guid>
{
    public static AccountingAccountId From(Guid value) => value == Guid.Empty ? throw new ArgumentException("Accounting account ID is required.", nameof(value)) : new(value);
}
