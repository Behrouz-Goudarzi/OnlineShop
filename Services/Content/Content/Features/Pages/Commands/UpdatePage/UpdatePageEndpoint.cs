using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Shared.Seedwork.Web;
using OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

namespace OnlineShop.Services.Content.Features.Pages.Commands.UpdatePage;

internal static class UpdatePageEndpoint
{
    internal static IEndpointRouteBuilder MapUpdatePageEndpoint(this IEndpointRouteBuilder endpoints) { endpoints.MapPut("/api/admin/content/pages/{id:guid}", UpdatePageHandler.HandleAsync).RequireAuthorization("BackOffice").AddEndpointFilter<ValidationEndpointFilter<CreatePageRequest>>(); return endpoints; }
}
