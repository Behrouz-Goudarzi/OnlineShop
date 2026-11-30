namespace OnlineShop.Services.Pos.Domain;

internal sealed class PosSale
{
    private readonly List<PosSaleLine> _lines = [];
    private readonly List<PosPayment> _payments = [];
    private PosSale() { CashierId = IdempotencyKey = RequestFingerprint = string.Empty; }

    private PosSale(Guid shiftId, Guid terminalId, string cashierId, string key, string fingerprint,
        long receiptNumber, DateTimeOffset createdAt, IReadOnlyList<PosSaleLine> lines, IReadOnlyList<PosPayment> payments)
    {
        if (shiftId == Guid.Empty || terminalId == Guid.Empty) throw new ArgumentException("Shift and terminal are required.");
        if (string.IsNullOrWhiteSpace(cashierId)) throw new ArgumentException("Cashier is required.", nameof(cashierId));
        if (string.IsNullOrWhiteSpace(key) || key.Length > 128) throw new ArgumentException("Idempotency key is invalid.", nameof(key));
        if (string.IsNullOrWhiteSpace(fingerprint) || fingerprint.Length != 64) throw new ArgumentException("Request fingerprint is invalid.", nameof(fingerprint));
        if (receiptNumber <= 0) throw new ArgumentOutOfRangeException(nameof(receiptNumber));
        if (lines.Count == 0) throw new ArgumentException("A sale needs at least one product.", nameof(lines));
        if (payments.Count == 0) throw new ArgumentException("A sale needs at least one payment.", nameof(payments));
        var total = lines.Sum(x => x.LineTotal);
        if (total <= 0) throw new ArgumentOutOfRangeException(nameof(lines));
        if (payments.Any(payment => payment.Amount <= 0) || payments.Sum(payment => payment.Amount) != total)
            throw new ArgumentException("Payment amounts must be positive and equal the sale total.", nameof(payments));

        Id = Guid.NewGuid(); ShiftId = shiftId; TerminalId = terminalId; CashierId = cashierId.Trim();
        IdempotencyKey = key.Trim(); RequestFingerprint = fingerprint; ReceiptNumber = receiptNumber;
        CreatedAt = createdAt; Total = total; _lines.AddRange(lines); _payments.AddRange(payments);
    }

    public Guid Id { get; private set; }
    public Guid ShiftId { get; private set; }
    public Guid TerminalId { get; private set; }
    public string CashierId { get; private set; }
    public string IdempotencyKey { get; private set; }
    public string RequestFingerprint { get; private set; }
    public long ReceiptNumber { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? VoidedAt { get; private set; }
    public string? VoidedBy { get; private set; }
    public string? VoidReason { get; private set; }
    public decimal Total { get; private set; }
    public IReadOnlyCollection<PosSaleLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<PosPayment> Payments => _payments.AsReadOnly();

    public static PosSale Record(Guid shiftId, Guid terminalId, string cashierId, string key, string fingerprint,
        long receiptNumber, DateTimeOffset createdAt, IReadOnlyList<PosSaleLine> lines, IReadOnlyList<PosPayment> payments) =>
        new(shiftId, terminalId, cashierId, key, fingerprint, receiptNumber, createdAt, lines, payments);

    public void Void(string supervisorId, string reason, DateTimeOffset at)
    {
        if (VoidedAt is not null) throw new InvalidOperationException("The sale is already voided.");
        if (string.IsNullOrWhiteSpace(supervisorId)) throw new ArgumentException("Supervisor is required.", nameof(supervisorId));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 3 || reason.Trim().Length > 500)
            throw new ArgumentException("A void reason between 3 and 500 characters is required.", nameof(reason));
        if (at < CreatedAt) throw new ArgumentOutOfRangeException(nameof(at));
        if (_payments.Any(payment => payment.Method != PosPaymentMethod.Cash))
            throw new InvalidOperationException("Only cash-only sales can be voided from this register.");
        VoidedAt = at; VoidedBy = supervisorId.Trim(); VoidReason = reason.Trim();
    }
}

internal sealed class PosSaleLine
{
    private PosSaleLine() { Name = string.Empty; }
    private PosSaleLine(Guid productId, string name, decimal unitPrice, decimal quantity, decimal lineTotal)
    {
        if (productId == Guid.Empty) throw new ArgumentException("Product is required.", nameof(productId));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name is required.", nameof(name));
        if (unitPrice <= 0 || quantity <= 0 || lineTotal <= 0) throw new ArgumentOutOfRangeException(nameof(quantity));
        Id = Guid.NewGuid(); ProductId = productId; Name = name.Trim(); UnitPrice = unitPrice; Quantity = quantity; LineTotal = lineTotal;
    }
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public string Name { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal LineTotal { get; private set; }
    public static PosSaleLine Create(Guid productId, string name, decimal unitPrice, decimal quantity, decimal lineTotal) => new(productId, name, unitPrice, quantity, lineTotal);
}

internal sealed class PosPayment
{
    private PosPayment() { }
    private PosPayment(PosPaymentMethod method, decimal amount)
    {
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        Id = Guid.NewGuid(); Method = method; Amount = amount;
    }
    public Guid Id { get; private set; }
    public PosPaymentMethod Method { get; private set; }
    public decimal Amount { get; private set; }
    public static PosPayment Create(PosPaymentMethod method, decimal amount) => new(method, amount);
}

internal enum PosPaymentMethod { Cash = 1, CardTerminal = 2, Welfare = 3 }

internal sealed class PosReceiptSequence
{
    private PosReceiptSequence() { }
    private PosReceiptSequence(Guid terminalId) { TerminalId = terminalId; NextNumber = 1; }
    public Guid TerminalId { get; private set; }
    public long NextNumber { get; private set; }
    public static PosReceiptSequence Start(Guid terminalId) => new(terminalId);
    public long TakeNext() { var next = NextNumber; NextNumber++; return next; }
}
