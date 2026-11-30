namespace OnlineShop.Services.Pos.Domain;

/// <summary>A cashier's auditable register session.</summary>
internal sealed class CashierShift
{
    private CashierShift() { CashierId = string.Empty; }

    private CashierShift(Guid terminalId, string cashierId, decimal openingCash, DateTimeOffset openedAt)
    {
        if (terminalId == Guid.Empty) throw new ArgumentException("A terminal is required.", nameof(terminalId));
        if (string.IsNullOrWhiteSpace(cashierId)) throw new ArgumentException("A cashier is required.", nameof(cashierId));
        if (openingCash < 0) throw new ArgumentOutOfRangeException(nameof(openingCash));
        Id = Guid.NewGuid();
        TerminalId = terminalId;
        CashierId = cashierId.Trim();
        OpeningCash = openingCash;
        ExpectedCash = openingCash;
        OpenedAt = openedAt;
    }

    public Guid Id { get; private set; }
    public Guid TerminalId { get; private set; }
    public string CashierId { get; private set; }
    public decimal OpeningCash { get; private set; }
    public decimal ExpectedCash { get; private set; }
    public decimal? ClosingCash { get; private set; }
    public decimal? CashDifference { get; private set; }
    public DateTimeOffset OpenedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public byte[] Version { get; private set; } = [];
    public bool IsOpen => ClosedAt is null;

    public static CashierShift Open(Guid terminalId, string cashierId, decimal openingCash, DateTimeOffset at) =>
        new(terminalId, cashierId, openingCash, at);

    public void Close(decimal countedCash, decimal expectedCash, DateTimeOffset at)
    {
        if (!IsOpen) throw new InvalidOperationException("The shift is already closed.");
        if (countedCash < 0 || expectedCash < 0) throw new ArgumentOutOfRangeException(nameof(countedCash));
        if (at < OpenedAt) throw new ArgumentOutOfRangeException(nameof(at));
        ClosingCash = countedCash;
        CashDifference = countedCash - expectedCash;
        ClosedAt = at;
    }

    public void RegisterCashSale(decimal cashAmount)
    {
        if (!IsOpen) throw new InvalidOperationException("A sale cannot be added to a closed shift.");
        if (cashAmount < 0) throw new ArgumentOutOfRangeException(nameof(cashAmount));
        ExpectedCash += cashAmount;
    }

    public void RegisterCashRefund(decimal cashAmount)
    {
        if (!IsOpen) throw new InvalidOperationException("A refund cannot be added to a closed shift.");
        if (cashAmount <= 0 || cashAmount > ExpectedCash) throw new ArgumentOutOfRangeException(nameof(cashAmount));
        ExpectedCash -= cashAmount;
    }
}
