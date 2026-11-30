namespace OnlineShop.Services.Pos.Domain;

internal sealed class PosHeldBasket
{
    private readonly List<PosHeldBasketLine> _lines = [];
    private PosHeldBasket() { CashierId = string.Empty; }

    private PosHeldBasket(Guid shiftId, Guid terminalId, string cashierId, DateTimeOffset heldAt,
        IReadOnlyList<PosHeldBasketLine> lines)
    {
        if (shiftId == Guid.Empty || terminalId == Guid.Empty) throw new ArgumentException("Shift and terminal are required.");
        if (string.IsNullOrWhiteSpace(cashierId)) throw new ArgumentException("Cashier is required.", nameof(cashierId));
        if (lines.Count is 0 or > 100) throw new ArgumentOutOfRangeException(nameof(lines));
        Id = Guid.NewGuid(); ShiftId = shiftId; TerminalId = terminalId; CashierId = cashierId.Trim(); HeldAt = heldAt;
        _lines.AddRange(lines);
    }

    public Guid Id { get; private set; }
    public Guid ShiftId { get; private set; }
    public Guid TerminalId { get; private set; }
    public string CashierId { get; private set; }
    public DateTimeOffset HeldAt { get; private set; }
    public DateTimeOffset? ResumedAt { get; private set; }
    public byte[] Version { get; private set; } = [];
    public IReadOnlyCollection<PosHeldBasketLine> Lines => _lines.AsReadOnly();
    public bool IsHeld => ResumedAt is null;

    public static PosHeldBasket Hold(Guid shiftId, Guid terminalId, string cashierId, DateTimeOffset heldAt,
        IReadOnlyList<PosHeldBasketLine> lines) => new(shiftId, terminalId, cashierId, heldAt, lines);

    public void Resume(DateTimeOffset at)
    {
        if (!IsHeld) throw new InvalidOperationException("This basket has already been resumed.");
        if (at < HeldAt) throw new ArgumentOutOfRangeException(nameof(at));
        ResumedAt = at;
    }
}

internal sealed class PosHeldBasketLine
{
    private PosHeldBasketLine() { Name = Barcode = SalesUnit = string.Empty; }
    private PosHeldBasketLine(Guid productId, string name, string? sku, string barcode, string salesUnit,
        decimal pricePerUnit, decimal minimumQuantity, decimal orderIncrement, decimal quantity)
    {
        if (productId == Guid.Empty || string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product is required.");
        if (pricePerUnit <= 0 || minimumQuantity <= 0 || orderIncrement <= 0 || quantity < minimumQuantity)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (barcode.Length > 80 || salesUnit.Length > 32 || (sku?.Length ?? 0) > 64)
            throw new ArgumentException("Product display data exceeds its limit.");
        Id = Guid.NewGuid(); ProductId = productId; Name = name.Trim(); Sku = sku?.Trim(); Barcode = barcode;
        SalesUnit = salesUnit; PricePerUnit = pricePerUnit; MinimumQuantity = minimumQuantity;
        OrderIncrement = orderIncrement; Quantity = quantity;
    }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Name { get; private set; }
    public string? Sku { get; private set; }
    public string Barcode { get; private set; }
    public string SalesUnit { get; private set; }
    public decimal PricePerUnit { get; private set; }
    public decimal MinimumQuantity { get; private set; }
    public decimal OrderIncrement { get; private set; }
    public decimal Quantity { get; private set; }

    public static PosHeldBasketLine Create(Guid productId, string name, string? sku, string barcode, string salesUnit,
        decimal pricePerUnit, decimal minimumQuantity, decimal orderIncrement, decimal quantity) =>
        new(productId, name, sku, barcode, salesUnit, pricePerUnit, minimumQuantity, orderIncrement, quantity);
}
