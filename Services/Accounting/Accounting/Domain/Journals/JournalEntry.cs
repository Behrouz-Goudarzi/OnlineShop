using OnlineShop.Shared.Seedwork;
using OnlineShop.Shared.Seedwork.Errors;
using OnlineShop.Services.Accounting.Domain.Journals.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Journals;

/// <summary>
/// An accounting journal entry. Once posted it is immutable (D-18): a correction is a reversing
/// entry that points back at the original, never an edit.
/// </summary>
internal sealed class JournalEntry : AggregateRoot<JournalEntryId>
{
    private readonly List<JournalLine> _lines = [];

    private JournalEntry(JournalEntryId id, DateOnly date, string description) : base(id)
    {
        Date = date;
        Description = string.IsNullOrWhiteSpace(description) ? throw new ArgumentException("Description is required.", nameof(description)) : description.Trim();
    }

    private JournalEntry() : base(default) { Description = string.Empty; }

    public DateOnly Date { get; private set; }
    public string Description { get; private set; }
    public JournalEntryStatus Status { get; private set; } = JournalEntryStatus.Draft;
    /// <summary>What produced the entry: <c>manual</c>, <c>invoice</c>, <c>refund</c>, <c>reversal</c>.</summary>
    public string Source { get; private set; } = "manual";
    /// <summary>The id of the thing that produced it (an invoice id, a refund id).</summary>
    public Guid? SourceId { get; private set; }
    /// <summary>Set on a reversing entry: the entry it corrects.</summary>
    public Guid? ReversalOfId { get; private set; }
    /// <summary>Assigned at posting, gap-free per fiscal year.</summary>
    public long? Number { get; private set; }
    public IReadOnlyCollection<JournalLine> Lines => _lines.AsReadOnly();

    public static JournalEntry Create(DateOnly date, string description) => new(JournalEntryId.New(), date, description);

    public static JournalEntry Create(DateOnly date, string description, string source, Guid? sourceId) =>
        new(JournalEntryId.New(), date, description) { Source = source, SourceId = sourceId };

    public void AddLine(AccountId accountId, decimal debit, decimal credit, string? description = null)
    {
        if (accountId.Value == Guid.Empty) throw new ArgumentException("Account is required.", nameof(accountId));
        if (debit < 0 || credit < 0 || (debit == 0 && credit == 0) || (debit > 0 && credit > 0))
            throw new ArgumentException("A journal line must contain either a debit or a credit amount.");
        if (Status != JournalEntryStatus.Draft) throw new InvalidOperationException("Posted entries cannot be changed.");
        _lines.Add(JournalLine.Create(Id, accountId, debit, credit, description));
    }

    public void Post() => Post(null);

    public void Post(long? number)
    {
        if (_lines.Count == 0) throw new InvalidOperationException("A journal entry must contain at least one line.");
        var debit = _lines.Sum(x => x.Debit);
        var credit = _lines.Sum(x => x.Credit);
        if (debit != credit)
            throw new DomainException(ErrorCodes.AccountingUnbalanced, "جمع بدهکار و بستانکار سند برابر نیست.", 400);
        Number = number;
        Status = JournalEntryStatus.Posted;
    }

    /// <summary>
    /// D-18: a correction is a new entry with the debits and credits swapped, dated in the open
    /// period, pointing at the original. The original is never touched.
    /// </summary>
    internal JournalEntry Reverse(DateOnly date, string? description = null)
    {
        if (Status != JournalEntryStatus.Posted)
            throw new DomainException(ErrorCodes.AccountingEntryPosted, "فقط سند ثبت‌شده قابل برگشت است.", 409);
        var reversal = Create(date, description ?? $"برگشت سند {Number}", "reversal", Id.Value);
        reversal.ReversalOfId = Id.Value;
        foreach (var line in _lines)
            reversal.AddLine(line.AccountId, line.Credit, line.Debit, line.Description);
        reversal.Post();
        return reversal;
    }
}
