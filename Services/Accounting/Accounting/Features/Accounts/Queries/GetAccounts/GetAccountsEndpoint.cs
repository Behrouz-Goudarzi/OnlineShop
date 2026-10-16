using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Accounting.Features.Accounts.Queries.GetAccounts;

internal static class GetAccountsEndpoint
{
    internal static IEndpointRouteBuilder MapGetAccountsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/accounting/accounts", async (IAccountingDbContext db, CancellationToken ct) => Results.Ok(await GetAccountsHandler.HandleAsync(db, ct)));
        return endpoints;
    }
}
