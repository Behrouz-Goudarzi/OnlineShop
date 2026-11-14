using FluentValidation;
using OnlineShop.Services.Shipping.Domain.Zones;
using System.Linq.Expressions;

namespace OnlineShop.Services.Shipping.Features.Zones;

public sealed record ShippingZoneRequest(string Name, string Code, string? Province, string? City);

internal sealed record ShippingZoneResponse(Guid Id, string Name, string Code, string? Province, string? City,
    bool Active);

internal sealed class ShippingZoneRequestValidator : AbstractValidator<ShippingZoneRequest>
{
    public ShippingZoneRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Province).MaximumLength(120);
        RuleFor(x => x.City).MaximumLength(120);
    }
}

internal static class ShippingZoneMappings
{
    internal static readonly Expression<Func<ShippingZone, ShippingZoneResponse>> Selector = zone =>
        new(zone.Id, zone.Name, zone.Code, zone.Province, zone.City, zone.Active);

    internal static ShippingZoneResponse ToResponse(this ShippingZone zone) =>
        new(zone.Id, zone.Name, zone.Code, zone.Province, zone.City, zone.Active);
}
