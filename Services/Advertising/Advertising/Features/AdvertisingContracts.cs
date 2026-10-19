using FluentValidation;
using OnlineShop.Services.Advertising.Domain;

namespace OnlineShop.Services.Advertising.Features;

public sealed record CampaignRequest(string Name, string Title, string? Description, string? ImageUrl, string TargetUrl,
    Placement Placement, Guid? ProductId, Guid? ContentPageId, DateTimeOffset StartAt, DateTimeOffset EndAt,
    int Priority, int MaxImpressions, int MaxClicks);

public sealed record CampaignResponse(Guid Id, string Name, string Title, string? Description, string? ImageUrl, string TargetUrl,
    Placement Placement, Guid? ProductId, Guid? ContentPageId, DateTimeOffset StartAt, DateTimeOffset EndAt,
    int Priority, int MaxImpressions, int MaxClicks, int Impressions, int Clicks, CampaignStatus Status, bool RequireDisclosure = true);

public sealed record AdvertisingPolicyRequest(bool Enabled, bool RequireDisclosure, int MaxAdsPerPlacement,
    int DefaultDurationDays, int FrequencyCapHours);
public sealed record AdvertisingPolicyResponse(bool Enabled, bool RequireDisclosure, int MaxAdsPerPlacement,
    int DefaultDurationDays, int FrequencyCapHours);

public sealed class CampaignRequestValidator : AbstractValidator<CampaignRequest>
{
    public CampaignRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(2, 120);
        RuleFor(x => x.Title).NotEmpty().Length(2, 200);
        RuleFor(x => x.TargetUrl).Must(x => Uri.TryCreate(x, UriKind.Absolute, out var uri) && uri.Scheme is "http" or "https").WithMessage("TargetUrl باید URL معتبر http یا https باشد.");
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxImpressions).GreaterThanOrEqualTo(0);
        RuleFor(x => x.MaxClicks).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ProductId).NotNull().When(x => x.Placement == Placement.Product);
        RuleFor(x => x.ContentPageId).NotNull().When(x => x.Placement == Placement.ContentPage);
        RuleFor(x => x.ProductId).Null().When(x => x.Placement != Placement.Product);
        RuleFor(x => x.ContentPageId).Null().When(x => x.Placement != Placement.ContentPage);
    }
}

public sealed class AdvertisingPolicyRequestValidator : AbstractValidator<AdvertisingPolicyRequest>
{
    public AdvertisingPolicyRequestValidator()
    {
        RuleFor(x => x.MaxAdsPerPlacement).InclusiveBetween(1, 50);
        RuleFor(x => x.DefaultDurationDays).InclusiveBetween(1, 3650);
        RuleFor(x => x.FrequencyCapHours).InclusiveBetween(0, 8760);
    }
}

internal static class AdvertisingMappings
{
    public static CampaignResponse ToResponse(this Campaign x, bool requireDisclosure = true) => new(x.Id, x.Name, x.Title, x.Description, x.ImageUrl, x.TargetUrl, x.Placement, x.ProductId, x.ContentPageId, x.StartAt, x.EndAt, x.Priority, x.MaxImpressions, x.MaxClicks, x.Impressions, x.Clicks, x.Status, requireDisclosure);
    public static AdvertisingPolicyResponse ToResponse(this AdvertisingPolicy x) => new(x.Enabled, x.RequireDisclosure, x.MaxAdsPerPlacement, x.DefaultDurationDays, x.FrequencyCapHours);
}
