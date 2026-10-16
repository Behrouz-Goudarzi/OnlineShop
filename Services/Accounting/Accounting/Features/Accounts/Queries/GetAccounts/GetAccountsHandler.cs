using Microsoft.EntityFrameworkCore;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Accounts.Enumerations;

namespace OnlineShop.Services.Accounting.Features.Accounts.Queries.GetAccounts;

internal static class GetAccountsHandler
{
    internal static async Task<IReadOnlyList<AccountItem>> HandleAsync(IAccountingDbContext db, CancellationToken cancellationToken) =>
        (await db.Query<Account>().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, Type = (int)x.Type, x.ParentId }).ToListAsync(cancellationToken))
            .Select(x => new AccountItem(x.Id.Value, x.Code, x.Name, ((AccountType)x.Type).ToString(), x.ParentId.HasValue ? x.ParentId.Value.Value : null)).ToArray();
}
