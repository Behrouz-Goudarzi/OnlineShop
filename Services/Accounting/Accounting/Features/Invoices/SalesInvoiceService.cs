using System.Globalization;
using System.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Invoices;
using OnlineShop.Services.Accounting.Domain.Invoices.Entities;
using OnlineShop.Services.Accounting.Domain.Invoices.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Periods;
using OnlineShop.Services.Accounting.Domain.Postings;
using OnlineShop.Services.Accounting.Domain.Sequences;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Accounting.Persistence;
using OnlineShop.Shared.Contracts;
using OnlineShop.Shared.Seedwork.Errors;

namespace OnlineShop.Services.Accounting.Features.Invoices;

/// <summary>
/// Issues the sales invoice when a payment settles (§7). The invoice number is gap-free per Jalali
/// fiscal year, the invoice is immutable, and the journal entry is written in the same transaction.
/// Issuing is idempotent per order: a retried callback returns the invoice that already exists.
/// </summary>
internal sealed class SalesInvoiceService(AccountingDbContext db, IOptions<AccountingOptions> options)
    : ISalesInvoiceService
{
    private static readonly PersianCalendar Persian = new();

    public async Task<SalesInvoiceResult> IssueAsync(IssueSalesInvoiceRequest request,
        CancellationToken cancellationToken = default)
    {
        var existing = await FindExistingAsync(request.OrderId, cancellationToken);
        if (existing is not null) return ToResult(existing, alreadyExisted: true);

        var issuedAt = request.PaidAt == default ? DateTimeOffset.UtcNow : request.PaidAt;
        var (year, start, end) = FiscalYearOf(issuedAt);
        var date = DateOnly.FromDateTime(issuedAt.UtcDateTime);

        // Serializable is what keeps the number gap-free: two invoices cannot read the same counter.
        await using var transaction = Transaction.Current is null
            ? await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var period = await db.Set<FiscalPeriod>().FirstOrDefaultAsync(x => x.Year == year, cancellationToken);
            if (period is null)
            {
                period = FiscalPeriod.Create(year, start, end);
                db.Set<FiscalPeriod>().Add(period);
                await db.SaveChangesAsync(cancellationToken);
            }
            period.EnsureOpen(date);

            var sequence = await db.Set<InvoiceSequence>().FirstOrDefaultAsync(x => x.FiscalYear == year, cancellationToken);
            if (sequence is null)
            {
                sequence = InvoiceSequence.Create(year);
                db.Set<InvoiceSequence>().Add(sequence);
            }
            var next = sequence.TakeNext();
            var number = $"{year}-{next:D5}";

            var invoice = Invoice.Issue(number, year, InvoiceKind.Sales, request.OrderId, request.CustomerId,
                request.CustomerName, request.Currency, request.Subtotal, request.Discount, request.Shipping,
                request.Tax, request.Total, issuedAt);
            foreach (var line in request.Lines)
                invoice.AddLine(InvoiceLine.Create(line.ProductId, line.ProductName, line.Quantity, line.UnitPrice,
                    line.LineDiscount, line.TaxRate, line.TaxAmount, line.LineTotal));
            db.Set<Invoice>().Add(invoice);
            await db.SaveChangesAsync(cancellationToken);

            await PostInvoiceAsync(invoice, date, cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return ToResult(invoice, alreadyExisted: false);
        }
        catch
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// The sale posting: receivable debited with the total, sales credited with the goods value and
    /// tax credited separately, so the tax breakdown on the invoice matches the ledger. Prices are
    /// tax-inclusive (D-04), so the goods value is the total minus the tax already inside it; adding
    /// the tax on top of the subtotal would double-count it and leave the entry unbalanced.
    /// A missing account is recorded as a posting failure instead of losing the sale.
    /// </summary>
    internal async Task<bool> PostInvoiceAsync(Invoice invoice, DateOnly date, CancellationToken cancellationToken)
    {
        var alreadyPosted = await db.Set<JournalEntry>()
            .AnyAsync(entry => entry.Source == "invoice" && entry.SourceId == invoice.Id.Value, cancellationToken);
        if (alreadyPosted) return true;

        var goods = invoice.Total - invoice.Tax;
        if (invoice.Total <= 0 || goods < 0)
        {
            db.Set<PostingFailure>().Add(PostingFailure.Record(invoice.Id.Value, invoice.OrderId,
                $"مبلغ فاکتور {invoice.Number} برای ثبت سند معتبر نیست (مبلغ {invoice.Total}، مالیات {invoice.Tax}).",
                DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            return false;
        }

        var codes = options.Value;
        var accounts = await db.Set<Account>()
            .Where(account => account.Code == codes.ReceivableAccountCode
                              || account.Code == codes.SalesAccountCode
                              || account.Code == codes.TaxPayableAccountCode)
            .ToDictionaryAsync(account => account.Code, account => account.Id, cancellationToken);

        var missing = new[] { codes.ReceivableAccountCode, codes.SalesAccountCode, codes.TaxPayableAccountCode }
            .Where(code => !accounts.ContainsKey(code)).ToArray();
        if (missing.Length > 0)
        {
            db.Set<PostingFailure>().Add(PostingFailure.Record(invoice.Id.Value, invoice.OrderId,
                $"سرفصل‌های حسابداری پیدا نشد: {string.Join(", ", missing)}", DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            return false;
        }

        var entry = JournalEntry.Create(date, $"فروش فاکتور {invoice.Number}", "invoice", invoice.Id.Value);
        entry.AddLine(accounts[codes.ReceivableAccountCode], invoice.Total, 0, $"فاکتور {invoice.Number}");
        if (goods > 0) entry.AddLine(accounts[codes.SalesAccountCode], 0, goods, "فروش کالا");
        if (invoice.Tax > 0) entry.AddLine(accounts[codes.TaxPayableAccountCode], 0, invoice.Tax, "مالیات بر ارزش افزوده");
        var journalNumber = await TakeJournalNumberAsync(date, cancellationToken);
        try
        {
            entry.Post(journalNumber);
        }
        catch (DomainException exception)
        {
            // An accounting problem must never fail a payment that already succeeded: the sale is
            // recorded as a posting failure and an admin fixes it from the reconciliation screen.
            db.Set<PostingFailure>().Add(PostingFailure.Record(invoice.Id.Value, invoice.OrderId,
                exception.Message, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(cancellationToken);
            return false;
        }

        db.Set<JournalEntry>().Add(entry);

        // A successful retry closes the failure that was waiting for this posting.
        var open = await db.Set<PostingFailure>()
            .Where(failure => failure.InvoiceId == invoice.Id.Value && failure.ResolvedAt == null)
            .ToListAsync(cancellationToken);
        foreach (var failure in open) failure.Resolve(DateTimeOffset.UtcNow);

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private Task<Invoice?> FindExistingAsync(Guid orderId, CancellationToken cancellationToken) =>
        db.Set<Invoice>().Include(invoice => invoice.Lines)
            .FirstOrDefaultAsync(invoice => invoice.OrderId == orderId && invoice.Kind == InvoiceKind.Sales,
                cancellationToken);

    /// <summary>
    /// The next journal number for the fiscal year that contains <paramref name="date"/>. It is taken
    /// inside the caller's transaction, so a rolled back posting does not burn a number.
    /// </summary>
    private async Task<long> TakeJournalNumberAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var year = Persian.GetYear(date.ToDateTime(TimeOnly.MinValue));
        var sequence = await db.Set<JournalSequence>()
            .FirstOrDefaultAsync(item => item.FiscalYear == year, cancellationToken);
        if (sequence is null)
        {
            sequence = JournalSequence.Create(year);
            db.Set<JournalSequence>().Add(sequence);
        }

        return sequence.TakeNext();
    }

    private static SalesInvoiceResult ToResult(Invoice invoice, bool alreadyExisted) =>
        new(invoice.Id.Value, invoice.Number, invoice.FiscalYear, invoice.Total, invoice.Currency, alreadyExisted);

    /// <summary>D-27: the fiscal year is the Jalali year, starting on Farvardin 1 and ending on Esfand 29/30.</summary>
    internal static (int Year, DateOnly Start, DateOnly End) FiscalYearOf(DateTimeOffset issuedAt)
    {
        var local = issuedAt.UtcDateTime;
        var year = Persian.GetYear(local);
        var start = DateOnly.FromDateTime(Persian.ToDateTime(year, 1, 1, 0, 0, 0, 0));
        var end = DateOnly.FromDateTime(Persian.ToDateTime(year, 12, Persian.GetDaysInMonth(year, 12), 23, 59, 59, 0));
        return (year, start, end);
    }
}
