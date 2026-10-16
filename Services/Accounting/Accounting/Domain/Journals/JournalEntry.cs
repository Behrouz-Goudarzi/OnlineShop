using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Journals.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Journals;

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
    public IReadOnlyCollection<JournalLine> Lines => _lines.AsReadOnly();

    public static JournalEntry Create(DateOnly date, string description) => new(JournalEntryId.New(), date, description);

    public void AddLine(AccountId accountId, decimal debit, decimal credit, string? description = null)
    {
        if (accountId.Value == Guid.Empty) throw new ArgumentException("Account is required.", nameof(accountId));
        if (debit < 0 || credit < 0 || (debit == 0 && credit == 0) || (debit > 0 && credit > 0))
            throw new ArgumentException("A journal line must contain either a debit or a credit amount.");
        if (Status != JournalEntryStatus.Draft) throw new InvalidOperationException("Posted entries cannot be changed.");
        _lines.Add(JournalLine.Create(Id, accountId, debit, credit, description));
    }

    public void Post()
    {
        if (_lines.Count == 0) throw new InvalidOperationException("A journal entry must contain at least one line.");
        var debit = _lines.Sum(x => x.Debit);
        var credit = _lines.Sum(x => x.Credit);
        if (debit != credit) throw new InvalidOperationException("Debits and credits must be equal.");
        Status = JournalEntryStatus.Posted;
    }
}
