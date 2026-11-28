namespace OnlineShop.Services.Orders.Domain.Orders.Enumerations;

/// <summary>What produced a timeline row. The client renders the icon and the copy from this.</summary>
internal enum OrderTimelineKind
{
    Created = 1,
    StatusChanged = 2,
    LineShipped = 3,
    LineCanceled = 4,
    Note = 5,
    DeliveryFailed = 6,
    PaymentSettled = 7
}

/// <summary>Why a delivery did not complete (§6). Each reason has its own follow-up rule.</summary>
internal enum DeliveryFailureReason
{
    CourierFailure = 1,
    LostParcel = 2,
    FailedAttempt = 3,
    WrongAddress = 4,
    RefusedCashOnDelivery = 5,
    Damaged = 6
}
