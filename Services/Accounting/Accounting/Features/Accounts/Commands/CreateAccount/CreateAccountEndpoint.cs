using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Accounting.Features.Accounts.Commands.CreateAccount;

internal static class CreateAccountEndpoint
{
    internal static IEndpointRouteBuilder MapCreateAccountEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/accounting/accounts", CreateAccountHandler.HandleAsync)
            .WithName("CreateAccountingAccount")
            .AddEndpointFilter<ValidationEndpointFilter<CreateAccountRequest>>();
        return endpoints;
    }
}
