namespace OnlineShop.Services.Accounting.Domain.Invoices.Enumerations;

/// <summary>A sale is a normal invoice; a correction is a credit note that points at the original.</summary>
internal enum InvoiceKind
{
    Sales = 1,
    CreditNote = 2
}

internal enum InvoiceStatus
{
    Issued = 1,
    Voided = 2
}
