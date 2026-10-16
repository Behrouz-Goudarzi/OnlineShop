using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace OnlineShop.Services.Catalog.Features.Products.Commands.AddBundleItem;

internal sealed class AddBundleItemValidator : AbstractValidator<AddBundleItemRequest>
{
    public AddBundleItemValidator()
    {
        RuleFor(request => request.ComponentProductId).NotEmpty();
        RuleFor(request => request.Quantity).GreaterThan(0);
    }
}
