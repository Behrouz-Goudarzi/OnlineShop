namespace OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;

internal sealed record CreateJournalEntryRequest(DateOnly Date, string Description, IReadOnlyList<JournalLineRequest> Lines, bool Post = false);
internal sealed record JournalLineRequest(Guid AccountId, decimal Debit, decimal Credit, string? Description = null);
