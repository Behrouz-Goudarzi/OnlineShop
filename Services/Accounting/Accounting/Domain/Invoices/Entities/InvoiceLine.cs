using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Invoices.Entities;

/// <summary>One immutable invoice line. The tax rate is the one the order stored (D-04).</summary>
internal sealed class InvoiceLine : Entity<InvoiceLineId>
{
    private InvoiceLine(Guid productId, string productName, decimal quantity, decimal unitPrice,
        decimal lineDiscount, decimal taxRate, decimal taxAmount, decimal lineTotal) : base(InvoiceLineId.New())
    {
        ProductId = productId;
        ProductName = productName;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineDiscount = lineDiscount;
        TaxRate = taxRate;
        TaxAmount = taxAmount;
        LineTotal = lineTotal;
    }

    private InvoiceLine() : base(default) { ProductName = string.Empty; }

    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineDiscount { get; private set; }
    /// <summary>The rate as a fraction (0.09 for 9%), exactly as the pricing engine used it.</summary>
    public decimal TaxRate { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal LineTotal { get; private set; }

    internal static InvoiceLine Create(Guid productId, string productName, decimal quantity, decimal unitPrice,
        decimal lineDiscount, decimal taxRate, decimal taxAmount, decimal lineTotal)
    {
        if (string.IsNullOrWhiteSpace(productName)) throw new ArgumentException("A product name is required.", nameof(productName));
        return new InvoiceLine(productId, productName.Trim(), quantity, unitPrice, lineDiscount, taxRate, taxAmount, lineTotal);
    }
}
