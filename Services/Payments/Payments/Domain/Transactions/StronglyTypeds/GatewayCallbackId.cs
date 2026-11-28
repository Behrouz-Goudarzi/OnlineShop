using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Payments.Domain.Transactions.StronglyTypeds;

internal readonly record struct GatewayCallbackId(Guid Value) : IStronglyTypedId<Guid>
{
    public static GatewayCallbackId New() => new(Guid.NewGuid());
}
