using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Accounting.Domain.Journals;

namespace OnlineShop.Services.Accounting.Features.Journals.Commands.CreateJournalEntry;

internal static class CreateJournalEntryHandler
{
    internal static async Task<IResult> HandleAsync(CreateJournalEntryRequest request, IAccountingDbContext db, CancellationToken cancellationToken)
    {
        var entry = JournalEntry.Create(request.Date, request.Description);
        foreach (var line in request.Lines)
            entry.AddLine(line.AccountId, line.Debit, line.Credit, line.Description);
        if (request.Post) entry.Post();
        db.Set<JournalEntry>().Add(entry);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/accounting/journal-entries/{entry.Id}", new CreateJournalEntryResponse(entry.Id, entry.Status.ToString()));
    }
}
