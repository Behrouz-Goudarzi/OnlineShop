using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using OnlineShop.Shared.Seedwork.Export;
using OnlineShop.Shared.Seedwork.Text;
using OnlineShop.Shared.Seedwork.Time;
using OnlineShop.Shared.Seedwork.ValueObjects;

namespace OnlineShop.Services.Orders.Features.Reports;

internal sealed record KpiSnapshot(decimal Revenue, int Orders, int PaidOrders, decimal AverageOrderValue,
    decimal ConversionRate, int PendingPayment, int AwaitingShipment, int Refunded, int Canceled);

internal sealed record DashboardReport(string From, string To, string Currency, KpiSnapshot Current,
    KpiSnapshot? Previous, DateTimeOffset GeneratedAt, IReadOnlyList<string> Notes);

internal sealed record TopProductRow(Guid ProductId, string Name, decimal Quantity, decimal Revenue);

/// <summary>
/// §10: server-side reports for the sales decisions the owner makes (revenue, orders, conversion,
/// average order value, what is waiting) with a period comparison, plus a formula-injection-safe CSV
/// of the same rows. Every number is computed from the order rows, and every window is bounded by
/// <see cref="ReportOptions"/>.
/// </summary>
internal static class ReportsEndpoints
{
    internal static IEndpointRouteBuilder MapReportsEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/admin/reports").RequireAuthorization("BackOffice");
        group.MapGet("/dashboard", DashboardAsync).WithName("GetDashboardReport");
        group.MapGet("/dashboard.csv", DashboardCsvAsync).WithName("DownloadDashboardReport");
        group.MapGet("/top-products", TopProductsAsync).WithName("GetTopProductsReport");
        group.MapGet("/top-products.csv", TopProductsCsvAsync).WithName("DownloadTopProductsReport");
        return endpoints;
    }

    private static (DateOnly From, DateOnly To) Window(DateOnly? from, DateOnly? to, ReportOptions options)
    {
        var today = TehranClock.Today(DateTimeOffset.UtcNow);
        var end = to ?? today;
        var start = from ?? end.AddDays(-(Math.Max(1, options.DefaultWindowDays) - 1));
        return (start, end);
    }

    private static async Task<IResult> DashboardAsync(IOrdersDbContext db, IOptions<ReportOptions> options,
        Currency currency, DateOnly? from, DateOnly? to, bool? compare, CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to, options.Value);
        var report = await DashboardReportHandler.HandleAsync(db, start, end, compare ?? true, currency.Code,
            options.Value, cancellationToken);
        return Results.Ok(report);
    }

    private static async Task<IResult> DashboardCsvAsync(IOrdersDbContext db, IOptions<ReportOptions> options,
        Currency currency, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to, options.Value);
        var report = await DashboardReportHandler.HandleAsync(db, start, end, compare: true, currency.Code,
            options.Value, cancellationToken);

        var rows = new List<IReadOnlyList<string?>>
        {
            new string?[] { "گزارش شاخص‌های فروش" },
            new string?[] { $"بازه: از {report.From} تا {report.To}" },
            new string?[] { $"تولید در تاریخ {TehranClock.ToJalali(report.GeneratedAt)}" },
            new string?[] { },
            new string?[] { "شاخص", "بازه جاری", "بازه پیشین", "تغییر" },
            Metric("درآمد (ریال)", report.Current.Revenue, report.Previous?.Revenue),
            Metric("تعداد سفارش", report.Current.Orders, report.Previous?.Orders),
            Metric("سفارش پرداخت‌شده", report.Current.PaidOrders, report.Previous?.PaidOrders),
            Metric("میانگین ارزش سفارش", report.Current.AverageOrderValue, report.Previous?.AverageOrderValue),
            Metric("نرخ تبدیل", report.Current.ConversionRate, report.Previous?.ConversionRate),
            Metric("در انتظار پرداخت", report.Current.PendingPayment, report.Previous?.PendingPayment),
            Metric("آمادهٔ ارسال", report.Current.AwaitingShipment, report.Previous?.AwaitingShipment),
            Metric("مرجوع‌شده", report.Current.Refunded, report.Previous?.Refunded),
            Metric("لغوشده", report.Current.Canceled, report.Previous?.Canceled)
        };
        foreach (var note in report.Notes) rows.Add(new string?[] { "یادداشت", note });
        var document = string.Empty;
        foreach (var row in rows) document += CsvWriter.Row(row.ToArray()) + "\r\n";

        return Results.File(CsvWriter.ToUtf8WithBom(document), "text/csv; charset=utf-8",
            $"sales-kpi-{report.From}_{report.To}.csv");
    }

    private static IReadOnlyList<string?> Metric(string name, decimal current, decimal? previous)
    {
        var currentText = Digits(current.ToString("0.####"));
        var previousText = previous is null ? "—" : Digits(previous.Value.ToString("0.####"));
        string change;
        if (previous is null) change = "—";
        else if (previous.Value == 0) change = current == 0 ? "۰٪" : "جدید";
        else change = Digits(decimal.Round((current - previous.Value) / previous.Value * 100, 1).ToString("0.#")) + "٪";
        return [name, currentText, previousText, change];
    }

    /// <summary>Numbers in a Persian export use Persian digits, the way the reader writes them.</summary>
    private static string Digits(string value) => PersianText.ToPersianDigits(value);

    private static async Task<IResult> TopProductsAsync(IOrdersDbContext db, IOptions<ReportOptions> options,
        DateOnly? from, DateOnly? to, int? take, CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to, options.Value);
        var rows = await DashboardReportHandler.TopProductsAsync(db, start, end,
            take ?? options.Value.TopProductsDefault, cancellationToken);
        return Results.Ok(rows);
    }

    private static async Task<IResult> TopProductsCsvAsync(IOrdersDbContext db, IOptions<ReportOptions> options,
        DateOnly? from, DateOnly? to, int? take, CancellationToken cancellationToken)
    {
        var (start, end) = Window(from, to, options.Value);
        var rows = await DashboardReportHandler.TopProductsAsync(db, start, end,
            take ?? options.Value.TopProductsDefault, cancellationToken);
        var document = CsvWriter.Document(["کالا", "شناسه", "مقدار فروش", "درآمد (ریال)"],
            rows.Select(row => (IReadOnlyList<string?>)
                [row.Name, row.ProductId.ToString(), row.Quantity.ToString("0.###"), row.Revenue.ToString("0")]));
        return Results.File(CsvWriter.ToUtf8WithBom(document), "text/csv; charset=utf-8",
            $"top-products-{start:yyyy-MM-dd}_{end:yyyy-MM-dd}.csv");
    }
}
