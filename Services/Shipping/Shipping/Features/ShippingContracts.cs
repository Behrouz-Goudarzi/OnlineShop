using FluentValidation;
using OnlineShop.Services.Shipping.Domain;

namespace OnlineShop.Services.Shipping.Features;

public sealed record ShippingMethodRequest(string Name, string Code, string? Description, DeliveryType DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, int SortOrder);
public sealed record ShippingZoneRequest(string Name, string Code, string? Province, string? City);
public sealed record DeliverySlotRequest(string Name, int? DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, int Capacity);
public sealed record ShippingQuoteRequest(decimal Subtotal, Guid ZoneId, Guid MethodId);
public sealed record ShippingMethodResponse(Guid Id, string Name, string Code, string? Description, DeliveryType DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, bool Active, int SortOrder);
public sealed record ShippingZoneResponse(Guid Id, string Name, string Code, string? Province, string? City, bool Active);
public sealed record DeliverySlotResponse(Guid Id, string Name, int? DayOfWeek, TimeSpan StartTime, TimeSpan EndTime, int Capacity, bool Active);
public sealed record ShippingQuoteResponse(Guid ZoneId, Guid MethodId, decimal Subtotal, decimal Fee);

public sealed class ShippingMethodRequestValidator : AbstractValidator<ShippingMethodRequest>
{ public ShippingMethodRequestValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.Code).NotEmpty().MaximumLength(50); RuleFor(x => x.BaseFee).GreaterThanOrEqualTo(0); RuleFor(x => x.FreeOverAmount).GreaterThanOrEqualTo(0).When(x => x.FreeOverAmount.HasValue); RuleFor(x => x.EstimatedDays).GreaterThanOrEqualTo(0); RuleFor(x => x.DeliveryType).IsInEnum(); } }
public sealed class ShippingZoneRequestValidator : AbstractValidator<ShippingZoneRequest>
{ public ShippingZoneRequestValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.Code).NotEmpty().MaximumLength(50); RuleFor(x => x.Province).MaximumLength(120); RuleFor(x => x.City).MaximumLength(120); } }
public sealed class DeliverySlotRequestValidator : AbstractValidator<DeliverySlotRequest>
{ public DeliverySlotRequestValidator() { RuleFor(x => x.Name).NotEmpty().MaximumLength(120); RuleFor(x => x.DayOfWeek).InclusiveBetween(0, 6).When(x => x.DayOfWeek.HasValue); RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime); RuleFor(x => x.Capacity).GreaterThan(0); } }
public sealed class ShippingQuoteRequestValidator : AbstractValidator<ShippingQuoteRequest>
{ public ShippingQuoteRequestValidator() { RuleFor(x => x.Subtotal).GreaterThanOrEqualTo(0); RuleFor(x => x.ZoneId).NotEmpty(); RuleFor(x => x.MethodId).NotEmpty(); } }

internal static class ShippingMappings
{
    public static ShippingMethodResponse ToResponse(this ShippingMethod x) => new(x.Id, x.Name, x.Code, x.Description, x.DeliveryType, x.BaseFee, x.FreeOverAmount, x.EstimatedDays, x.Active, x.SortOrder);
    public static ShippingZoneResponse ToResponse(this ShippingZone x) => new(x.Id, x.Name, x.Code, x.Province, x.City, x.Active);
    public static DeliverySlotResponse ToResponse(this DeliverySlot x) => new(x.Id, x.Name, x.DayOfWeek, x.StartTime, x.EndTime, x.Capacity, x.Active);
}
