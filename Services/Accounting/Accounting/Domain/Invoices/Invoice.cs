using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Services.Accounting.Domain.Invoices.Entities;
using OnlineShop.Services.Accounting.Domain.Invoices.Enumerations;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Invoices;

/// <summary>
/// An issued invoice. It is immutable by construction: there is no method that changes an amount,
/// and a correction is a separate <see cref="InvoiceKind.CreditNote"/> that points at the original.
/// The number is gap-free per fiscal year and is assigned by the issuer, never by the client.
/// </summary>
internal sealed class Invoice : AggregateRoot<InvoiceId>
{
    private readonly List<InvoiceLine> _lines = [];

    private Invoice(InvoiceId id, string number, int fiscalYear, InvoiceKind kind, Guid orderId, Guid? customerId,
        string customerName, string currency, decimal subtotal, decimal discount, decimal shipping, decimal tax,
        decimal total, DateTimeOffset issuedAt, Guid? creditNoteForId) : base(id)
    {
        Number = number;
        FiscalYear = fiscalYear;
        Kind = kind;
        OrderId = orderId;
        CustomerId = customerId;
        CustomerName = customerName;
        Currency = currency;
        Subtotal = subtotal;
        Discount = discount;
        Shipping = shipping;
        Tax = tax;
        Total = total;
        IssuedAt = issuedAt;
        CreditNoteForId = creditNoteForId;
    }

    private Invoice() : base(default) { Number = string.Empty; CustomerName = string.Empty; Currency = "IRR"; }

    public string Number { get; private set; }
    public int FiscalYear { get; private set; }
    public InvoiceKind Kind { get; private set; }
    public InvoiceStatus Status { get; private set; } = InvoiceStatus.Issued;
    public Guid OrderId { get; private set; }
    public Guid? CustomerId { get; private set; }
    public string CustomerName { get; private set; }
    public string Currency { get; private set; }
    public decimal Subtotal { get; private set; }
    public decimal Discount { get; private set; }
    public decimal Shipping { get; private set; }
    public decimal Tax { get; private set; }
    public decimal Total { get; private set; }
    public DateTimeOffset IssuedAt { get; private set; }
    /// <summary>Set on a credit note: the invoice it corrects.</summary>
    public Guid? CreditNoteForId { get; private set; }
    public IReadOnlyCollection<InvoiceLine> Lines => _lines.AsReadOnly();

    internal static Invoice Issue(string number, int fiscalYear, InvoiceKind kind, Guid orderId, Guid? customerId,
        string customerName, string currency, decimal subtotal, decimal discount, decimal shipping, decimal tax,
        decimal total, DateTimeOffset issuedAt, Guid? creditNoteForId = null)
    {
        if (string.IsNullOrWhiteSpace(number)) throw new ArgumentException("An invoice number is required.", nameof(number));
        if (orderId == Guid.Empty) throw new ArgumentException("An order id is required.", nameof(orderId));
        if (total < 0) throw new ArgumentOutOfRangeException(nameof(total), "An invoice total cannot be negative.");
        if (kind == InvoiceKind.CreditNote && creditNoteForId is null)
            throw new DomainException(ErrorCodes.RequestInvalid, "یادداشت اعتباری باید به فاکتور اصلی اشاره کند.", 400);
        return new Invoice(InvoiceId.New(), number.Trim(), fiscalYear, kind, orderId, customerId,
            string.IsNullOrWhiteSpace(customerName) ? "مشتری" : customerName.Trim(),
            string.IsNullOrWhiteSpace(currency) ? "IRR" : currency.Trim(), subtotal, discount, shipping, tax, total,
            issuedAt, creditNoteForId);
    }

    internal void AddLine(InvoiceLine line) => _lines.Add(line);
}
