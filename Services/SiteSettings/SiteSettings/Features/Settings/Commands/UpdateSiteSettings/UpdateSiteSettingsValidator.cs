using FluentValidation;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;

internal sealed class UpdateSiteSettingsValidator : AbstractValidator<UpdateSiteSettingsRequest>
{
    public UpdateSiteSettingsValidator()
    {
        RuleFor(x => x.SiteName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SiteDescription).NotNull().MaximumLength(500);
    }
}
