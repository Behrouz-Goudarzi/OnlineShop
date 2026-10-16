using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Journals;
using OnlineShop.Services.Accounting.Domain.Journals.Entities;
using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;
using OnlineShop.Services.Accounting.Domain.Journals.Enumerations;

namespace OnlineShop.Services.Accounting.Features.Journals.Queries.GetTrialBalance;

internal static class GetTrialBalanceHandler
{
    internal static async Task<IReadOnlyList<TrialBalanceItem>> HandleAsync(IAccountingDbContext db, CancellationToken cancellationToken)
    {
        var rows = await db.Query<JournalLine>()
            .Join(db.Query<JournalEntry>().Where(x => x.Status == JournalEntryStatus.Posted), line => line.JournalEntryId, entry => entry.Id, (line, _) => line)
            .Join(db.Query<Account>(), line => line.AccountId, account => account.Id, (line, account) => new { line, account })
            .GroupBy(x => new { x.account.Id, x.account.Code, x.account.Name, x.account.Type })
            .Select(group => new { AccountId = group.Key.Id, group.Key.Code, group.Key.Name, Type = (int)group.Key.Type, Debit = group.Sum(x => x.line.Debit), Credit = group.Sum(x => x.line.Credit) })
            .OrderBy(x => x.Code)
            .ToListAsync(cancellationToken);

        return rows.Select(x => new TrialBalanceItem(x.AccountId.Value, x.Code, x.Name, ((AccountType)x.Type).ToString(), x.Debit, x.Credit)).ToArray();
    }
}
