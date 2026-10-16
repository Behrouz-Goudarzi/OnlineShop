using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace OnlineShop.Services.Accounting.Features.Journals.Queries.GetTrialBalance;

internal static class GetTrialBalanceEndpoint
{
    internal static IEndpointRouteBuilder MapGetTrialBalanceEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/accounting/trial-balance", async (IAccountingDbContext db, CancellationToken ct) => Results.Ok(await GetTrialBalanceHandler.HandleAsync(db, ct)));
        return endpoints;
    }
}
