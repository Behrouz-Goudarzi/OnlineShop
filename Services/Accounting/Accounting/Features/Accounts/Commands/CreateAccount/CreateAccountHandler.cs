using Microsoft.AspNetCore.Http;
using OnlineShop.Services.Accounting.Domain.Accounts;
using OnlineShop.Services.Accounting.Domain.Shared.StronglyTypeds;

namespace OnlineShop.Services.Accounting.Features.Accounts.Commands.CreateAccount;

internal static class CreateAccountHandler
{
    internal static async Task<IResult> HandleAsync(CreateAccountRequest request, IAccountingDbContext db, CancellationToken cancellationToken)
    {
        var account = Account.Create(request.Code, request.Name, request.Type, request.ParentId.HasValue ? AccountId.From(request.ParentId.Value) : null);
        db.Set<Account>().Add(account);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/accounting/accounts/{account.Id.Value}", new CreateAccountResponse(account.Id.Value));
    }
}
