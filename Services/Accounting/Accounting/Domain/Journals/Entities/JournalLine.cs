using OnlineShop.Shared.Seedwork;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Domain.Journals.Entities;

internal sealed class JournalLine : Entity<JournalLineId>
{
    private JournalLine(JournalEntryId journalEntryId, AccountId accountId, decimal debit, decimal credit, string? description) : base(JournalLineId.New())
    {
        JournalEntryId = journalEntryId; AccountId = accountId; Debit = debit; Credit = credit; Description = description?.Trim();
    }

    private JournalLine() : base(default) { }
    public JournalEntryId JournalEntryId { get; private set; }
    public AccountId AccountId { get; private set; }
    public decimal Debit { get; private set; }
    public decimal Credit { get; private set; }
    public string? Description { get; private set; }
    internal static JournalLine Create(JournalEntryId journalEntryId, AccountId accountId, decimal debit, decimal credit, string? description) => new(journalEntryId, accountId, debit, credit, description);
}
