using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Orders.Domain.Orders;

/// <summary>
/// The single place that decides which order status changes are legal (prompt §3 slice 5).
/// Every transition method on the aggregate goes through here, so an illegal jump through the
/// API is rejected with the stable <c>order.invalid_transition</c> code.
/// </summary>
internal static class OrderStatusMachine
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> Allowed = new Dictionary<OrderStatus, OrderStatus[]>
    {
        [OrderStatus.Draft] = [OrderStatus.PendingPayment, OrderStatus.Canceled],
        [OrderStatus.PendingPayment] = [OrderStatus.Paid, OrderStatus.Expired, OrderStatus.Canceled],
        [OrderStatus.Paid] = [OrderStatus.Processing, OrderStatus.Canceled, OrderStatus.Refunded],
        [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.PartiallyShipped, OrderStatus.Canceled, OrderStatus.Refunded],
        // §6: a partly shipped order can be completed, cancelled for the rest, or refunded.
        [OrderStatus.PartiallyShipped] = [OrderStatus.Shipped, OrderStatus.Delivered, OrderStatus.Canceled, OrderStatus.Refunded],
        [OrderStatus.Shipped] = [OrderStatus.Delivered, OrderStatus.DeliveryFailed, OrderStatus.Refunded],
        // §6: a failed delivery can be retried (back to Shipped) or closed.
        [OrderStatus.DeliveryFailed] = [OrderStatus.Shipped, OrderStatus.Canceled, OrderStatus.Refunded],
        [OrderStatus.Delivered] = [OrderStatus.Refunded],
        [OrderStatus.Expired] = [],
        [OrderStatus.Canceled] = [],
        [OrderStatus.Refunded] = []
    };

    /// <summary>
    /// <see cref="OrderStatus.Cancelled"/> (6) is a legacy value that means the same thing as
    /// <see cref="OrderStatus.Canceled"/> (9). New writes always store 9 so one status has one value.
    /// </summary>
    internal static OrderStatus Normalize(OrderStatus status) =>
        status == OrderStatus.Cancelled ? OrderStatus.Canceled : status;

    internal static bool IsReplay(OrderStatus current, OrderStatus target) =>
        Normalize(current) == Normalize(target);

    internal static bool CanTransition(OrderStatus from, OrderStatus to) =>
        Allowed.TryGetValue(from, out var targets) && targets.Contains(to);

    internal static void EnsureCanTransition(OrderStatus from, OrderStatus to)
    {
        if (!CanTransition(from, to))
            throw new DomainException(ErrorCodes.OrderInvalidTransition,
                $"تغییر وضعیت سفارش از «{Label(from)}» به «{Label(to)}» مجاز نیست.", 409);
    }

    /// <summary>
    /// The statuses an order sits in while it is still waiting for the warehouse. The fulfilment
    /// SLA (§6) is measured from the moment the order entered one of these.
    /// </summary>
    internal static bool IsAwaitingFulfilment(OrderStatus status) =>
        status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.PartiallyShipped;

    internal static string Label(OrderStatus status) => status switch
    {
        OrderStatus.Draft => "پیش‌نویس",
        OrderStatus.PendingPayment => "در انتظار پرداخت",
        OrderStatus.Paid => "پرداخت‌شده",
        OrderStatus.Processing => "در حال آماده‌سازی",
        OrderStatus.PartiallyShipped => "ارسال جزئی",
        OrderStatus.Shipped => "ارسال‌شده",
        OrderStatus.Delivered => "تحویل‌شده",
        OrderStatus.DeliveryFailed => "تحویل ناموفق",
        OrderStatus.Expired => "منقضی‌شده",
        OrderStatus.Canceled or OrderStatus.Cancelled => "لغوشده",
        OrderStatus.Refunded => "بازپرداخت‌شده",
        _ => status.ToString()
    };
}
