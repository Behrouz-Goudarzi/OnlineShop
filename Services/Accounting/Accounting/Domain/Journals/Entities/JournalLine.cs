using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.Accounting.Domain.Journals.Entities;

internal sealed class JournalLine : Entity<Guid>
{
    private JournalLine(Guid journalEntryId, Guid accountId, decimal debit, decimal credit, string? description) : base(Guid.NewGuid())
    {
        JournalEntryId = journalEntryId; AccountId = accountId; Debit = debit; Credit = credit; Description = description?.Trim();
    }

    private JournalLine() : base(Guid.Empty) { }
    public Guid JournalEntryId { get; private set; }
    public Guid AccountId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Description { get; private set; }
    internal static JournalLine Create(Guid journalEntryId, Guid accountId, decimal debit, decimal credit, string? description) => new(journalEntryId, accountId, debit, credit, description);
}
