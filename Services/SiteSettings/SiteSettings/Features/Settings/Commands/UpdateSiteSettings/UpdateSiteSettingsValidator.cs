using FluentValidation;

namespace OnlineShop.Services.SiteSettings.Features.Settings.Commands.UpdateSiteSettings;

internal sealed class UpdateSiteSettingsValidator : AbstractValidator<UpdateSiteSettingsRequest>
{
    public UpdateSiteSettingsValidator()
    {
        RuleFor(x => x.SiteName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SiteDescription).NotNull().MaximumLength(500);
        RuleFor(x => x.AboutTitle).MaximumLength(200);
        RuleFor(x => x.AboutSubtitle).MaximumLength(500);
        RuleFor(x => x.AboutHeroImageUrl).MaximumLength(2000);
        RuleFor(x => x.AboutBody).MaximumLength(20000);
        RuleFor(x => x.AboutHighlights).MaximumLength(4000);
        RuleFor(x => x.ContactPageTitle).MaximumLength(200);
        RuleFor(x => x.ContactPageContent).MaximumLength(20000);
        RuleFor(x => x.RulesPageTitle).MaximumLength(200);
        RuleFor(x => x.RulesPageContent).MaximumLength(20000);
    }
}
