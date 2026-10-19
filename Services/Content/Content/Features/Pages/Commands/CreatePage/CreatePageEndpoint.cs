using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

internal static class CreatePageEndpoint
{
    internal static IEndpointRouteBuilder MapCreatePageEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPost("/api/admin/content/pages", CreatePageHandler.HandleAsync).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<CreatePageRequest>>(); return endpoints; }
}
