using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Orders.Domain.Orders;
using OnlineShop.Services.Orders.Domain.Orders.Enumerations;
using OnlineShop.Shared.Seedwork.Time;

namespace OnlineShop.Services.Orders.Features.Reports;

/// <summary>
/// The KPI numbers behind the back-office dashboard (§10). They are computed from the order rows
/// themselves — never from a second, hand-maintained counter — so the dashboard and the order list
/// can never disagree. The paid family is the set of statuses that mean the money is in the shop:
/// Paid, Processing, PartiallyShipped, Shipped and Delivered. A Refunded or Canceled order does not
/// count as revenue, and a Draft is not a sale.
/// </summary>
internal static class DashboardReportHandler
{
    private static readonly OrderStatus[] PaidFamily =
    [
        OrderStatus.Paid, OrderStatus.Processing, OrderStatus.PartiallyShipped,
        OrderStatus.Shipped, OrderStatus.Delivered
    ];

    internal static async Task<DashboardReport> HandleAsync(IOrdersDbContext db, DateOnly from, DateOnly to,
        bool compare, string currency, ReportOptions options, CancellationToken cancellationToken)
    {
        var notes = new List<string>();
        var (windowFrom, windowTo) = Clamp(from, to, options, notes);
        var current = await AggregateAsync(db, windowFrom, windowTo, options, notes, cancellationToken);
        KpiSnapshot? previous = null;
        if (compare)
        {
            var length = windowTo.DayNumber - windowFrom.DayNumber;
            previous = await AggregateAsync(db, windowFrom.AddDays(-length), windowFrom, options, notes,
                cancellationToken);
        }

        return new DashboardReport(windowFrom.ToString("yyyy-MM-dd"), windowTo.ToString("yyyy-MM-dd"), currency,
            current, previous, DateTimeOffset.UtcNow, notes);
    }

    /// <summary>Clamps the window and reports what it did, so a caller knows the numbers cover less.</summary>
    private static (DateOnly From, DateOnly To) Clamp(DateOnly from, DateOnly to, ReportOptions options,
        List<string> notes)
    {
        var today = TehranClock.Today(DateTimeOffset.UtcNow);
        if (to > today) { to = today; notes.Add("تاریخ پایان بعد از امروز بود و به امروز محدود شد."); }
        if (from > to) { from = to; notes.Add("تاریخ شروع بعد از پایان بود و با آن برابر شد."); }
        var days = to.DayNumber - from.DayNumber + 1;
        var max = Math.Max(1, options.MaxWindowDays);
        if (days > max)
        {
            from = to.AddDays(-(max - 1));
            notes.Add($"بازه به حداکثر {max} روز محدود شد.");
        }
        return (from, to);
    }

    private static async Task<KpiSnapshot> AggregateAsync(IOrdersDbContext db, DateOnly from, DateOnly to,
        ReportOptions options, List<string> notes, CancellationToken cancellationToken)
    {
        var start = TehranClock.StartOfDayUtc(from);
        var end = TehranClock.EndOfDayExclusiveUtc(to);
        var cap = Math.Max(1, options.MaxOrdersScanned);

        var scanned = await db.Query<Order>()
            .Where(order => order.Status != OrderStatus.Draft &&
                            order.CreatedAt >= start && order.CreatedAt < end)
            .OrderBy(order => order.CreatedAt)
            .Select(order => new OrderScan(order.Status, order.CreatedAt, order.OrderDiscount,
                order.ShippingFee,
                order.Lines.Select(line => new LineScan(line.UnitPrice, line.Quantity, line.DiscountPercent))
                    .ToList()))
            .Take(cap)
            .ToListAsync(cancellationToken);

        if (scanned.Count == cap)
            notes.Add($"برای این بازه بیشتر از {cap} سفارش وجود دارد؛ اعداد این گزارش بخشی از داده‌ها است.");

        decimal revenue = 0;
        var orders = scanned.Count;
        var paidOrders = 0;
        var pendingPayment = 0;
        var awaitingShipment = 0;
        var refunded = 0;
        var canceled = 0;
        foreach (var order in scanned)
        {
            switch (order.Status)
            {
                case OrderStatus.PendingPayment: pendingPayment++; break;
                case OrderStatus.Paid: awaitingShipment++; break;
                case OrderStatus.Refunded: refunded++; break;
                case OrderStatus.Canceled:
                case OrderStatus.Cancelled: canceled++; break;
            }
            if (!PaidFamily.Contains(order.Status)) continue;
            paidOrders++;
            revenue += OrderTotal(order);
        }

        var aov = paidOrders == 0 ? 0 : decimal.Round(revenue / paidOrders, 0, MidpointRounding.AwayFromZero);
        var conversion = orders == 0 ? 0 : decimal.Round((decimal)paidOrders / orders, 4);
        return new KpiSnapshot(revenue, orders, paidOrders, aov, conversion, pendingPayment, awaitingShipment,
            refunded, canceled);
    }

    /// <summary>
    /// The same arithmetic <see cref="Order.Total"/> performs, applied to the projected columns because
    /// the stored total is derived from the lines and is not a column a query can sum.
    /// </summary>
    private static decimal OrderTotal(OrderScan order)
    {
        decimal gross = 0;
        foreach (var line in order.Lines)
        {
            var lineGross = decimal.Round(line.UnitPrice * line.Quantity, 0, MidpointRounding.AwayFromZero);
            var discount = decimal.Round(lineGross * line.DiscountPercent / 100m, 0, MidpointRounding.AwayFromZero);
            gross += lineGross - discount;
        }
        return Math.Max(0, gross - order.OrderDiscount + order.ShippingFee);
    }

    /// <summary>Top products by revenue inside the window, from the real order lines.</summary>
    internal static async Task<IReadOnlyList<TopProductRow>> TopProductsAsync(IOrdersDbContext db, DateOnly from,
        DateOnly to, int take, CancellationToken cancellationToken)
    {
        var start = TehranClock.StartOfDayUtc(from);
        var end = TehranClock.EndOfDayExclusiveUtc(to);
        var rows = await db.Query<Order>()
            .Where(order => order.CreatedAt >= start && order.CreatedAt < end && PaidFamily.Contains(order.Status))
            .SelectMany(order => order.Lines)
            .Select(line => new LineScan(line.UnitPrice, line.Quantity, line.DiscountPercent)
            {
                ProductId = line.ProductId.Value,
                Name = line.ProductName
            })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(line => new { line.ProductId, line.Name })
            .Select(group => new TopProductRow(group.Key.ProductId, group.Key.Name,
                group.Sum(line => line.Quantity),
                group.Sum(line => decimal.Round(line.UnitPrice * line.Quantity, 0, MidpointRounding.AwayFromZero) -
                                  decimal.Round(line.UnitPrice * line.Quantity * line.DiscountPercent / 100m, 0,
                                      MidpointRounding.AwayFromZero))))
            .OrderByDescending(row => row.Revenue)
            .Take(Math.Clamp(take, 1, 100))
            .ToArray();
    }

    private sealed record OrderScan(OrderStatus Status, DateTimeOffset CreatedAt, decimal OrderDiscount,
        decimal ShippingFee, List<LineScan> Lines);

    private sealed record LineScan(decimal UnitPrice, decimal Quantity, decimal DiscountPercent)
    {
        public Guid ProductId { get; init; }
        public string Name { get; init; } = string.Empty;
    }
}
