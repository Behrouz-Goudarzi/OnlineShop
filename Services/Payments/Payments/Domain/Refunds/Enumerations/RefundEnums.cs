namespace OnlineShop.Services.Payments.Domain.Refunds.Enumerations;

/// <summary>Where the money goes back to. D-06: wallet by default, the gateway on request.</summary>
internal enum RefundDestination
{
    Wallet = 1,
    Gateway = 2
}

internal enum RefundStatus
{
    Requested = 1,
    Succeeded = 2,
    Failed = 3
}
