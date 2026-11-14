using FluentValidation;

namespace OnlineShop.Services.Shipping.Features.Quotes;

public sealed record ShippingQuoteRequest(decimal Subtotal, Guid ZoneId, Guid MethodId);

internal sealed record ShippingQuoteResponse(Guid ZoneId, Guid MethodId, decimal Subtotal, decimal Fee);

internal sealed class ShippingQuoteRequestValidator : AbstractValidator<ShippingQuoteRequest>
{
    public ShippingQuoteRequestValidator()
    {
        RuleFor(x => x.Subtotal).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ZoneId).NotEmpty();
        RuleFor(x => x.MethodId).NotEmpty();
    }
}
