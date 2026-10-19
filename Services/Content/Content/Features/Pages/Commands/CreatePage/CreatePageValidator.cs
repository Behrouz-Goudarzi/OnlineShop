using FluentValidation;

namespace OnlineShop.Services.Content.Features.Pages.Commands.CreatePage;

internal sealed class CreatePageValidator : AbstractValidator<CreatePageRequest>
{
    public CreatePageValidator() { RuleFor(x => x.Title).NotEmpty().MaximumLength(200); RuleFor(x => x.Slug).NotEmpty().MaximumLength(160); RuleFor(x => x.Body).NotEmpty(); RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0); }
}
