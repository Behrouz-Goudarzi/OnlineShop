using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Invoices.Entities;
using OnlineShop.Services.Accounting.Domain.Invoices.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Periods;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;
using OnlineShop.Shared.Seedwork.Errors;
using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// §7 invoices and accounting: gap-free numbering shape, immutability, the closed-period guard and
/// the reversing entry. IDs T-INV-001 … T-INV-007.
/// </summary>
public sealed class InvoiceAccountingTests
{
    private static readonly DateTimeOffset IssuedAt = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid OrderId = Guid.Parse("66666666-6666-6666-6666-666666666666");

    private static Invoice NewInvoice(decimal subtotal = 1_000_000, decimal discount = 0, decimal shipping = 50_000,
        decimal tax = 90_000)
    {
        var invoice = Invoice.Issue("1405-00001", 1405, InvoiceKind.Sales, OrderId, Guid.NewGuid(), "مشتری آزمایشی",
            "TOM", subtotal, discount, shipping, tax, subtotal - discount + shipping, IssuedAt);
        invoice.AddLine(InvoiceLine.Create(Guid.NewGuid(), "زعفران", 2, 500_000, 0, 0.09m, tax, subtotal));
        return invoice;
    }

    [Fact] // T-INV-001
    public void An_issued_invoice_keeps_its_number_and_amounts()
    {
        var invoice = NewInvoice();

        Assert.Equal("1405-00001", invoice.Number);
        Assert.Equal(1405, invoice.FiscalYear);
        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.Single(invoice.Lines);
        Assert.Equal(90_000, invoice.Tax);
    }

    [Fact] // T-INV-002
    public void A_credit_note_must_point_at_the_invoice_it_corrects()
    {
        var error = Assert.Throws<DomainException>(() => Invoice.Issue("1405-00002", 1405, InvoiceKind.CreditNote,
            OrderId, null, "مشتری", "TOM", 0, 0, 0, 0, 0, IssuedAt));

        Assert.Equal(ErrorCodes.RequestInvalid, error.Code);
    }

    [Fact] // T-INV-003
    public void A_closed_period_rejects_a_posting_inside_it()
    {
        var period = FiscalPeriod.Create(1405, new DateOnly(2026, 3, 21), new DateOnly(2027, 3, 20));
        period.Close(IssuedAt);

        var error = Assert.Throws<DomainException>(() => period.EnsureOpen(new DateOnly(2026, 11, 28)));

        Assert.Equal(ErrorCodes.AccountingPeriodClosed, error.Code);
        Assert.Equal(409, error.StatusCode);
    }

    [Fact] // T-INV-004
    public void A_closed_period_can_be_reopened_and_closed_again()
    {
        var period = FiscalPeriod.Create(1405, new DateOnly(2026, 3, 21), new DateOnly(2027, 3, 20));
        period.Close(IssuedAt);
        period.Reopen();

        period.EnsureOpen(new DateOnly(2026, 11, 28));
        Assert.False(period.IsClosed);
        period.Close(IssuedAt);
        Assert.True(period.IsClosed);
    }

    [Fact] // T-INV-005
    public void An_unbalanced_entry_cannot_be_posted()
    {
        var entry = JournalEntry.Create(new DateOnly(2026, 11, 28), "سند نامتوازن");
        entry.AddLine(AccountId.New(), 100, 0);
        entry.AddLine(AccountId.New(), 0, 90);

        var error = Assert.Throws<DomainException>(entry.Post);

        Assert.Equal(ErrorCodes.AccountingUnbalanced, error.Code);
    }

    [Fact] // T-INV-006
    public void Reversing_an_entry_swaps_debits_and_credits_and_points_back()
    {
        var receivable = AccountId.New();
        var sales = AccountId.New();
        var entry = JournalEntry.Create(new DateOnly(2026, 11, 28), "فروش", "invoice", Guid.NewGuid());
        entry.AddLine(receivable, 1_090_000, 0);
        entry.AddLine(sales, 0, 1_090_000);
        entry.Post(7);

        var reversal = entry.Reverse(new DateOnly(2026, 11, 29));

        Assert.Equal(entry.Id.Value, reversal.ReversalOfId);
        Assert.Equal("reversal", reversal.Source);
        Assert.Equal(entry.Lines.Sum(line => line.Debit), reversal.Lines.Sum(line => line.Credit));
        Assert.Equal(entry.Lines.Sum(line => line.Credit), reversal.Lines.Sum(line => line.Debit));
        Assert.Equal(1_090_000, reversal.Lines.Sum(line => line.Debit));
    }

    [Fact] // T-INV-007
    public void The_invoice_counter_is_gap_free_per_year()
    {
        var sequence = OnlineShop.Services.Accounting.Domain.Sequences.InvoiceSequence.Create(1405);

        Assert.Equal(1, sequence.TakeNext());
        Assert.Equal(2, sequence.TakeNext());
        Assert.Equal(3, sequence.TakeNext());
    }

    [Fact] // G10: PDF text extraction verifies embedded Persian font output.
    public void The_invoice_pdf_extracts_persian_text_and_digits()
    {
        var bytes = OnlineShop.Services.Accounting.Features.Invoices.InvoicePdfRenderer.Render(NewInvoice(), "فروشگاه آزمایشی");

        using var pdf = PdfDocument.Open(bytes);
        var text = string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
        var logicalText = string.Join("\n", text.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => new string(line.Normalize(NormalizationForm.FormKC).Reverse().ToArray())));

        Assert.Single(pdf.GetPages());
        Assert.Contains("زعفران", logicalText);
        Assert.Contains("۱۴۰۵", text);
        Assert.Contains("۰۰۰۰۱", text);
        Assert.Contains("فروشگاه آزمایشی", logicalText);
    }
}
