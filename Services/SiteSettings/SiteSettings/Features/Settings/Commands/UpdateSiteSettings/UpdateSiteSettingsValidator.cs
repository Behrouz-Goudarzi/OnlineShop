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
        RuleFor(x => x.HeroEyebrow).MaximumLength(200);
        RuleFor(x => x.HeroTitle).MaximumLength(200);
        RuleFor(x => x.HeroSubtitle).MaximumLength(500);
        RuleFor(x => x.HeroImageUrl).MaximumLength(2000).Must(BeHttpUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.HeroImageUrl))
            .WithMessage("نشانی تصویر هیرو باید یک آدرس کامل http یا https باشد.");
        RuleFor(x => x.TrustBadgeScriptUrl).MaximumLength(2000).Must(BeHttpsUrl)
            .When(x => !string.IsNullOrWhiteSpace(x.TrustBadgeScriptUrl))
            .WithMessage("نشانی اسکریپت نماد اعتماد باید یک آدرس کامل https باشد.");
        RuleFor(x => x).Must(x => !x.TrustBadgeEnabled || BeHttpsUrl(x.TrustBadgeScriptUrl))
            .WithName(nameof(UpdateSiteSettingsRequest.TrustBadgeScriptUrl))
            .WithMessage("برای فعال‌کردن نماد اعتماد، نشانی اسکریپت https الزامی است.");
    }

    private static bool BeHttpUrl(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static bool BeHttpsUrl(string? value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host) &&
        uri.Scheme == Uri.UriSchemeHttps;
}
