namespace OnlineShop.Services.Orders.Domain.Orders.Enumerations;
// Numeric values 1-6 are persisted already; retain them for existing rows/API clients.
// 11 and 12 are appended so every earlier value keeps its meaning.
internal enum OrderStatus
{
    Draft = 1,
    PendingPayment = 2,
    Confirmed = PendingPayment,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Paid = 7,
    Expired = 8,
    Canceled = 9,
    Refunded = 10,
    /// <summary>Some lines are on their way and the rest are still being prepared (§6).</summary>
    PartiallyShipped = 11,
    /// <summary>Courier failure, lost parcel, a refused cash-on-delivery parcel or a failed attempt.</summary>
    DeliveryFailed = 12
}
