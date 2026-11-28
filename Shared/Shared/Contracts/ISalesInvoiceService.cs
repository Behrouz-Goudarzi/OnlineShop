namespace OnlineShop.Shared.Contracts;

/// <summary>One invoice line, already priced: the tax rate and the tax amount are the ones the order stored (D-04).</summary>
public sealed record InvoiceLineInput(
    Guid ProductId,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal LineDiscount,
    decimal TaxRate,
    decimal TaxAmount,
    decimal LineTotal);

/// <summary>
/// Everything an invoice needs, assembled by the module that owns the order. Accounting never reads
/// the order tables; it receives this snapshot and writes an immutable invoice plus its journal entry.
/// </summary>
public sealed record IssueSalesInvoiceRequest(
    Guid OrderId,
    Guid? CustomerId,
    string CustomerName,
    string Currency,
    decimal Subtotal,
    decimal Discount,
    decimal Shipping,
    decimal Tax,
    decimal Total,
    DateTimeOffset PaidAt,
    IReadOnlyCollection<InvoiceLineInput> Lines);

public sealed record SalesInvoiceResult(Guid InvoiceId, string Number, int FiscalYear, decimal Total, string Currency,
    bool AlreadyExisted);

/// <summary>
/// The only way another module asks for an invoice. Issuing is idempotent per order, so a retried
/// payment callback cannot create a second invoice.
/// </summary>
public interface ISalesInvoiceService
{
    Task<SalesInvoiceResult> IssueAsync(IssueSalesInvoiceRequest request, CancellationToken cancellationToken = default);
}
