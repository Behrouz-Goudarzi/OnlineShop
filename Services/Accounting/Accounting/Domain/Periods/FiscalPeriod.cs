using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Periods;

/// <summary>
/// A fiscal period. A closed period rejects every new posting (D-18); a correction inside a closed
/// period is a reversing entry in the open period, never an edit of the old one.
/// </summary>
internal sealed class FiscalPeriod : AggregateRoot<FiscalPeriodId>
{
    private FiscalPeriod(FiscalPeriodId id, int year, DateOnly start, DateOnly end) : base(id)
    {
        if (end <= start) throw new ArgumentOutOfRangeException(nameof(end), "The period must end after it starts.");
        Year = year;
        Start = start;
        End = end;
    }

    private FiscalPeriod() : base(default) { }

    public int Year { get; private set; }
    public DateOnly Start { get; private set; }
    public DateOnly End { get; private set; }
    public bool IsClosed { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }

    public bool Contains(DateOnly date) => date >= Start && date <= End;

    internal static FiscalPeriod Create(int year, DateOnly start, DateOnly end) => new(FiscalPeriodId.New(), year, start, end);

    internal void Close(DateTimeOffset now)
    {
        if (IsClosed) throw new DomainException(ErrorCodes.AccountingPeriodClosed, "این دورهٔ مالی قبلاً بسته شده است.", 409);
        IsClosed = true;
        ClosedAt = now;
    }

    internal void Reopen()
    {
        if (!IsClosed) throw new DomainException(ErrorCodes.RequestInvalid, "این دورهٔ مالی باز است.", 409);
        IsClosed = false;
        ClosedAt = null;
    }

    /// <summary>D-18: a posting into a closed period is rejected with a stable code.</summary>
    internal void EnsureOpen(DateOnly date)
    {
        if (IsClosed && Contains(date))
            throw new DomainException(ErrorCodes.AccountingPeriodClosed,
                $"دورهٔ مالی {Year} بسته است و ثبت سند در آن مجاز نیست.", 409);
    }
}
