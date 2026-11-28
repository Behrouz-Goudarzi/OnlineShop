using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Accounting.Domain.Sequences;

/// <summary>
/// The gap-free journal counter, one row per fiscal year. A posted entry gets its number from here
/// inside the same transaction that writes it, so the ledger has no holes (D-18).
/// </summary>
internal sealed class JournalSequence
{
    private JournalSequence() { }

    public int FiscalYear { get; private set; }
    public long LastNumber { get; private set; }

    public static JournalSequence Create(int fiscalYear) => new() { FiscalYear = fiscalYear, LastNumber = 0 };

    public long TakeNext()
    {
        LastNumber += 1;
        return LastNumber;
    }
}
