using OnlineShop.Shared.Kernel;
using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Inventory.Domain.Purchasing.Entities;
using OnlineShop.Services.Inventory.Domain.Purchasing.Enumerations;
using OnlineShop.Services.Inventory.Domain.Purchasing.Events;
using OnlineShop.Services.Inventory.Domain.Shared.StronglyTypeds;
using OnlineShop.Services.Inventory.Domain.Shared.ValueObjects;

namespace OnlineShop.Services.Inventory.Domain.Purchasing;

/// <summary>Supplier invoice and receiving document. Posting stock is triggered by its received domain event.</summary>
internal sealed class PurchaseReceipt : AggregateRoot<PurchaseReceiptId>
{
    private readonly List<PurchaseReceiptLine> _lines = [];
    private PurchaseReceipt(PurchaseReceiptId id, SupplierId supplierId, StockLocationId destinationLocationId,
        string invoiceNumber, DateTimeOffset purchasedAt) : base(id)
    {
        if (supplierId.IsEmpty || destinationLocationId.IsEmpty) throw new ArgumentException("Supplier and destination location are required.");
        SupplierId = supplierId; DestinationLocationId = destinationLocationId; InvoiceNumber = Guard.NotEmpty(invoiceNumber, nameof(invoiceNumber));
        PurchasedAt = purchasedAt; Status = PurchaseReceiptStatus.Draft;
    }
    private PurchaseReceipt() : base(default) { InvoiceNumber = string.Empty; Status = null!; }
    public SupplierId SupplierId { get; private set; }
    public StockLocationId DestinationLocationId { get; private set; }
    public string InvoiceNumber { get; private set; }
    public DateTimeOffset PurchasedAt { get; private set; }
    public DateTimeOffset? ReceivedAt { get; private set; }
    public PurchaseReceiptStatus Status { get; private set; }
    public IReadOnlyCollection<PurchaseReceiptLine> Lines => _lines.AsReadOnly();
    public Money Total => _lines.Aggregate(Money.Create(0, _lines.FirstOrDefault()?.UnitCost.Currency ?? "IRR"), (total, line) => Money.Create(total.Amount + line.LineCost.Amount, total.Currency));
    public static PurchaseReceipt Create(SupplierId supplierId, StockLocationId destinationLocationId, string invoiceNumber, DateTimeOffset purchasedAt) => new(PurchaseReceiptId.New(), supplierId, destinationLocationId, invoiceNumber, purchasedAt);
    public void AddLine(CatalogProductId productId, decimal quantity, decimal unitCost, string currency)
    {
        EnsureDraft();
        if (_lines.Any(line => line.ProductId == productId)) throw new InvalidOperationException("A product can only appear once on a purchase receipt.");
        if (_lines.Count > 0 && !string.Equals(_lines[0].UnitCost.Currency, currency, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("All purchase receipt lines must use the same currency.");
        _lines.Add(PurchaseReceiptLine.Create(productId, InventoryQuantity.Positive(quantity), Money.Create(unitCost, currency)));
    }
    public void Receive(DateTimeOffset receivedAt)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("A purchase receipt needs at least one line before receiving.");
        if (receivedAt < PurchasedAt) throw new ArgumentException("Receiving time cannot be before purchase time.", nameof(receivedAt));
        ReceivedAt = receivedAt; Status = PurchaseReceiptStatus.Received;
        AddDomainEvent(new PurchaseReceiptReceivedDomainEvent(Id, SupplierId, DestinationLocationId, receivedAt, DateTimeOffset.UtcNow));
    }
    public void Cancel() { EnsureDraft(); Status = PurchaseReceiptStatus.Cancelled; }
    private void EnsureDraft() { if (Status != PurchaseReceiptStatus.Draft) throw new InvalidOperationException("Only draft purchase receipts can be changed."); }
}
