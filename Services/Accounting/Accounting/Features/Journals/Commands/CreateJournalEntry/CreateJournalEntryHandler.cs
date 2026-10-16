using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;

internal static class CreateJournalEntryHandler
{
    internal static async Task<IResult> HandleAsync(CreateJournalEntryRequest request, IAccountingDbContext db, CancellationToken cancellationToken)
    {
        var entry = JournalEntry.Create(request.Date, request.Description);
        foreach (var line in request.Lines)
            entry.AddLine(AccountId.From(line.AccountId), line.Debit, line.Credit, line.Description);
        if (request.Post) entry.Post();
        db.Set<JournalEntry>().Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/accounting/journal-entries/{entry.Id.Value}", new CreateJournalEntryResponse(entry.Id.Value, entry.Status.ToString()));
    }
}
