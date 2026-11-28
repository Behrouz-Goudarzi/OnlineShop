namespace OnlineShop.Services.Returns.Domain.ReturnRequests.Enumerations;

public enum ReturnStatus
{
    Requested = 1,
    Approved = 2,
    Rejected = 3,
    Inspected = 4,
    Refunded = 5,
    Canceled = 6
}

/// <summary>
/// Why the customer is sending the goods back. The reason decides two rules: whether the goods are
/// returnable at all (D-06 carve-out) and whether shipping is refunded (D-07).
/// </summary>
public enum ReturnReason
{
    CustomerChangedMind = 1,
    Defective = 2,
    WrongItem = 3,
    Damaged = 4,
    LateDelivery = 5,
    Other = 6
}

/// <summary>Where the money goes. Wallet is the default (D-06); the gateway needs inspection first.</summary>
public enum RefundDestination
{
    Wallet = 1,
    OriginalGateway = 2
}
