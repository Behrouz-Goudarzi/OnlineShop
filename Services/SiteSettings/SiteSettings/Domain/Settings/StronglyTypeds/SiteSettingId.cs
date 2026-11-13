using OnlineShop.Shared.Seedwork;

namespace OnlineShop.Services.SiteSettings.Domain.Settings.StronglyTypeds;

public readonly record struct SiteSettingId(Guid Value) : IStronglyTypedId<Guid>
{
    public static SiteSettingId Singleton => new(Guid.Parse("00000000-0000-0000-0000-000000000001"));
    public static SiteSettingId Parse(string value) => Guid.TryParse(value, out var id) ? new(id) : throw new FormatException("شناسه تنظیمات سایت معتبر نیست.");
    public static explicit operator Guid(SiteSettingId id) => id.Value;
}
