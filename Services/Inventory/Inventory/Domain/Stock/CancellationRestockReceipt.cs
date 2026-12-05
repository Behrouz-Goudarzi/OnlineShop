namespace OnlineShop.Services.Inventory.Domain.Stock;

internal sealed class CancellationRestockReceipt
{
    private CancellationRestockReceipt() { Fingerprint = string.Empty; Reason = string.Empty; Lines = []; }

    public Guid OperationId { get; private set; }
    public string Fingerprint { get; private set; }
    public string Reason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public List<CancellationRestockReceiptLine> Lines { get; private set; }

    public static CancellationRestockReceipt Create(Guid operationId, string fingerprint, string reason,
        DateTimeOffset createdAt, IReadOnlyCollection<CancellationRestockReceiptLine> lines) => new()
    {
        OperationId = operationId,
        Fingerprint = fingerprint,
        Reason = reason,
        CreatedAt = createdAt,
        Lines = lines.ToList()
    };
}

internal sealed class CancellationRestockReceiptLine
{
    private CancellationRestockReceiptLine() { }

    public Guid Id { get; private set; }
    public Guid OperationId { get; private set; }
    public Guid ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    public static CancellationRestockReceiptLine Create(Guid operationId, Guid productId, decimal quantity) => new()
    {
        Id = Guid.NewGuid(),
        OperationId = operationId,
        ProductId = productId,
        Quantity = quantity
    };
}
