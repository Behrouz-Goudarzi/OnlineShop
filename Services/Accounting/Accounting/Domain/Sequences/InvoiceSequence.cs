using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Accounting.Domain.Sequences;

/// <summary>
/// The gap-free invoice counter, one row per fiscal year. The number is taken inside a serializable
/// transaction that also writes the invoice, so a failed issue leaves no hole in the sequence.
/// </summary>
internal sealed class InvoiceSequence
{
    private InvoiceSequence() { }

    public int FiscalYear { get; private set; }
    public long LastNumber { get; private set; }

    public static InvoiceSequence Create(int fiscalYear) => new() { FiscalYear = fiscalYear, LastNumber = 0 };

    public long TakeNext()
    {
        LastNumber += 1;
        return LastNumber;
    }
}
