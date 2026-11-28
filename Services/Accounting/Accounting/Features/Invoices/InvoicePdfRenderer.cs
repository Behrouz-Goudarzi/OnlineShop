using System.Reflection;
using System.Text;
using OnlineShop.Services.Accounting.Domain.Invoices;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace OnlineShop.Services.Accounting.Features.Invoices;

/// <summary>
/// Renders the invoice as a PDF (§7): right-to-left Persian, Persian digits, and the tax breakdown
/// per line. The Vazirmatn font ships inside the assembly, so the output looks the same on every host.
/// </summary>
internal static class InvoicePdfRenderer
{
    private const string RegularFont = "Vazirmatn-Regular.ttf";
    private const string BoldFont = "Vazirmatn-Bold.ttf";
    private static readonly object Gate = new();
    private static bool _ready;

    internal static byte[] Render(Invoice invoice, string shopName)
    {
        EnsureFonts();
        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(style => style.FontFamily("Vazirmatn").FontSize(10));
                page.ContentFromRightToLeft();

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().Column(column =>
                        {
                            column.Item().Text(shopName).FontSize(16).Bold();
                            column.Item().Text($"فاکتور فروش شمارهٔ {Digits(invoice.Number)}").FontSize(11);
                            column.Item().Text($"تاریخ صدور: {Jalali(invoice.IssuedAt)}").FontSize(9);
                        });
                        row.ConstantItem(120).AlignLeft().Column(column =>
                        {
                            column.Item().Text($"مشتری: {invoice.CustomerName}").FontSize(9);
                            column.Item().Text($"وضعیت: {(invoice.Status == Domain.Invoices.Enumerations.InvoiceStatus.Issued ? "صادرشده" : "باطل")}").FontSize(9);
                        });
                    });
                    header.Item().PaddingTop(8).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                });

                page.Content().PaddingVertical(10).Column(column =>
                {
                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(4);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(2);
                            columns.RelativeColumn(1.6f);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(2);
                        });

                        table.Header(header =>
                        {
                            foreach (var title in new[] { "کالا", "مقدار", "قیمت واحد", "تخفیف", "مالیات", "جمع" })
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(4).Text(title).Bold().FontSize(9);
                        });

                        foreach (var line in invoice.Lines)
                        {
                            table.Cell().Padding(4).Text(line.ProductName).FontSize(9);
                            table.Cell().Padding(4).Text(Money(line.Quantity)).FontSize(9);
                            table.Cell().Padding(4).Text(Money(line.UnitPrice)).FontSize(9);
                            table.Cell().Padding(4).Text(Money(line.LineDiscount)).FontSize(9);
                            table.Cell().Padding(4).Text($"{Money(line.TaxAmount)} ({Percent(line.TaxRate)})").FontSize(9);
                            table.Cell().Padding(4).Text(Money(line.LineTotal)).FontSize(9);
                        }
                    });

                    column.Item().PaddingTop(12).AlignLeft().Width(220).Column(totals =>
                    {
                        Total(totals, "جمع کالاها", invoice.Subtotal);
                        Total(totals, "تخفیف", -invoice.Discount);
                        Total(totals, "هزینهٔ ارسال", invoice.Shipping);
                        Total(totals, "مالیات بر ارزش افزوده", invoice.Tax);
                        totals.Item().PaddingTop(4).BorderTop(1).BorderColor(Colors.Grey.Medium).PaddingTop(4)
                            .Text($"مبلغ قابل پرداخت: {Money(invoice.Total)} {CurrencyLabel(invoice.Currency)}").Bold();
                    });
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("این فاکتور به‌صورت خودکار صادر شده و قابل ویرایش نیست.").FontSize(8);
                });
            });
        });

        return doc.GeneratePdf();
    }

    private static void Total(ColumnDescriptor column, string label, decimal amount) =>
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label).FontSize(9);
            row.ConstantItem(110).AlignLeft().Text(Money(amount)).FontSize(9);
        });

    private static string CurrencyLabel(string currency) => currency switch
    {
        "TOM" => "تومان",
        "IRR" => "ریال",
        _ => currency
    };

    /// <summary>Persian digits everywhere the customer reads a number.</summary>
    internal static string Digits(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
            builder.Append(character is >= '0' and <= '9' ? (char)('۰' + (character - '0')) : character);
        return builder.ToString();
    }

    private static string Money(decimal amount) =>
        Digits(amount.ToString("N0", System.Globalization.CultureInfo.InvariantCulture));

    private static string Percent(decimal rate) => Digits((rate * 100m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)) + "٪";

    private static string Jalali(DateTimeOffset value)
    {
        var calendar = new System.Globalization.PersianCalendar();
        var local = value.UtcDateTime;
        return Digits($"{calendar.GetYear(local):0000}/{calendar.GetMonth(local):00}/{calendar.GetDayOfMonth(local):00}");
    }

    private static void EnsureFonts()
    {
        lock (Gate)
        {
            if (_ready) return;
            QuestPDF.Settings.License = LicenseType.Community;
            var assembly = Assembly.GetExecutingAssembly();
            using var regular = Open(assembly, RegularFont);
            using var bold = Open(assembly, BoldFont);
            FontManager.RegisterFontFromStream(regular);
            FontManager.RegisterFontFromStream(bold);
            _ready = true;
        }
    }

    private static Stream Open(Assembly assembly, string name)
    {
        var resource = assembly.GetManifestResourceNames()
            .FirstOrDefault(item => item.EndsWith(name, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"The invoice font {name} is missing from the assembly.");
        return assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"The invoice font {name} could not be read.");
    }
}
