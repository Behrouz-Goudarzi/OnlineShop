using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using OnlineShop.Services.Shipping.Persistence;
using OnlineShop.Shared.Seedwork.Web;

namespace OnlineShop.Services.Shipping.Features.Zones.Commands.SetZoneMethods;

public sealed record SetZoneMethodsRequest(IReadOnlyList<Guid>? MethodIds);

internal sealed class SetZoneMethodsRequestValidator : AbstractValidator<SetZoneMethodsRequest>
{
    public SetZoneMethodsRequestValidator() =>
        RuleFor(x => x.MethodIds).NotNull().WithMessage("فهرست روش‌های ارسال الزامی است.");
}

internal static class SetZoneMethodsEndpoint
{
    internal static IEndpointRouteBuilder MapSetZoneMethodsEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut("/api/admin/shipping/zones/{zoneId:guid}/methods",
                (Guid zoneId, SetZoneMethodsRequest request, IShippingDbContext db, CancellationToken ct) =>
                    SetZoneMethodsHandler.HandleAsync(zoneId, request, db, ct))
            .RequireAuthorization("BackOffice")
            .AddEndpointFilter<ValidationEndpointFilter<SetZoneMethodsRequest>>();
        return endpoints;
    }
}
