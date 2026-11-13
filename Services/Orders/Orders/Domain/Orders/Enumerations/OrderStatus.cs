namespace OnlineShop.Services.Orders.Domain.Orders.Enumerations;
// Numeric values 1-6 are persisted already; retain them for existing rows/API clients.
internal enum OrderStatus { Draft = 1, PendingPayment = 2, Confirmed = PendingPayment, Processing = 3, Shipped = 4, Delivered = 5, Cancelled = 6, Paid = 7, Expired = 8, Canceled = 9, Refunded = 10 }
