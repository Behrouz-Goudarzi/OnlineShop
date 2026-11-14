using FluentValidation;
using OnlineShop.Services.Shipping.Domain;
using OnlineShop.Services.Shipping.Domain.Methods;
using System.Linq.Expressions;

namespace OnlineShop.Services.Shipping.Features.Methods;

public sealed record ShippingMethodRequest(string Name, string Code, string? Description, DeliveryType DeliveryType,
    decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, int SortOrder);

internal sealed record ShippingMethodResponse(Guid Id, string Name, string Code, string? Description,
    DeliveryType DeliveryType, decimal BaseFee, decimal? FreeOverAmount, int EstimatedDays, bool Active, int SortOrder);

internal sealed class ShippingMethodRequestValidator : AbstractValidator<ShippingMethodRequest>
{
    public ShippingMethodRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.DeliveryType).IsInEnum();
        RuleFor(x => x.BaseFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.FreeOverAmount).GreaterThanOrEqualTo(0).When(x => x.FreeOverAmount.HasValue);
        RuleFor(x => x.EstimatedDays).GreaterThanOrEqualTo(0);
    }
}

internal static class ShippingMethodMappings
{
    internal static readonly Expression<Func<ShippingMethod, ShippingMethodResponse>> Selector = method =>
        new(method.Id, method.Name, method.Code, method.Description, method.DeliveryType, method.BaseFee,
            method.FreeOverAmount, method.EstimatedDays, method.Active, method.SortOrder);

    internal static ShippingMethodResponse ToResponse(this ShippingMethod method) => new(method.Id, method.Name,
        method.Code, method.Description, method.DeliveryType, method.BaseFee, method.FreeOverAmount,
        method.EstimatedDays, method.Active, method.SortOrder);
}
