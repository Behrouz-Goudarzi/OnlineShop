using OnlineShop.Services.SiteSettings.Domain;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class SiteSettingTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UpdateIdentity_rejects_blank_site_name(string siteName)
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateIdentity(siteName, "توضیح", null, null));
    }

    [Fact]
    public void UpdateIdentity_rejects_site_name_longer_than_120()
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateIdentity(new string('a', 121), "توضیح", null, null));
    }

    [Fact]
    public void UpdateIdentity_rejects_site_description_longer_than_500()
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateIdentity("فروشگاه", new string('b', 501), null, null));
    }

    [Fact]
    public void UpdateIdentity_rejects_null_site_description()
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateIdentity("فروشگاه", null!, null, null));
    }

    [Fact]
    public void UpdateScripts_sets_audit_only_when_a_script_value_changes()
    {
        var setting = new SiteSetting();
        var firstActor = Guid.NewGuid();
        var secondActor = Guid.NewGuid();

        setting.UpdateScripts(null, null, null, firstActor);
        Assert.Null(setting.ScriptsUpdatedAt);
        Assert.Null(setting.ScriptsUpdatedByUserId);

        setting.UpdateScripts("<script>1</script>", null, null, firstActor);
        Assert.NotNull(setting.ScriptsUpdatedAt);
        Assert.Equal(firstActor, setting.ScriptsUpdatedByUserId);
        var changedAt = setting.ScriptsUpdatedAt;

        setting.UpdateScripts("<script>1</script>", null, null, secondActor);
        Assert.Equal(changedAt, setting.ScriptsUpdatedAt);
        Assert.Equal(firstActor, setting.ScriptsUpdatedByUserId);
    }

    [Fact]
    public void SetMaintenanceMode_toggles_mode_and_message()
    {
        var setting = new SiteSetting();

        setting.SetMaintenanceMode(true, "در حال به‌روزرسانی");

        Assert.True(setting.MaintenanceMode);
        Assert.Equal("در حال به‌روزرسانی", setting.MaintenanceMessage);

        setting.SetMaintenanceMode(false, null);

        Assert.False(setting.MaintenanceMode);
        Assert.Null(setting.MaintenanceMessage);
    }

    [Fact]
    public void New_site_setting_exposes_contact_and_rules_defaults()
    {
        var setting = new SiteSetting();

        Assert.Equal("تماس با ما", setting.ContactPageTitle);
        Assert.False(string.IsNullOrWhiteSpace(setting.ContactPageContent));
        Assert.Equal("قوانین و مقررات", setting.RulesPageTitle);
        Assert.False(string.IsNullOrWhiteSpace(setting.RulesPageContent));
        Assert.Equal("فروشگاه حبوتئین", setting.SiteName);
        Assert.Equal("فروشگاه آنلاین شما", setting.SiteDescription);
        Assert.Equal(DateTimeOffset.UnixEpoch, setting.UpdatedAt);
    }

    [Fact]
    public void StorefrontHero_trims_values_and_converts_whitespace_to_null()
    {
        var setting = new SiteSetting();

        setting.UpdateStorefrontHero("  تازه  ", "  خرید روزانه  ", " توضیح ", " https://example.test/hero.webp ");

        Assert.Equal("تازه", setting.HeroEyebrow);
        Assert.Equal("خرید روزانه", setting.HeroTitle);
        Assert.Equal("توضیح", setting.HeroSubtitle);
        Assert.Equal("https://example.test/hero.webp", setting.HeroImageUrl);
        setting.UpdateStorefrontHero(" ", "", "\t", null);
        Assert.Null(setting.HeroEyebrow);
        Assert.Null(setting.HeroTitle);
        Assert.Null(setting.HeroSubtitle);
        Assert.Null(setting.HeroImageUrl);
    }

    [Theory]
    [InlineData(201, 0, 0)]
    [InlineData(0, 201, 0)]
    [InlineData(0, 0, 501)]
    public void StorefrontHero_rejects_values_over_maximum_length(int eyebrowLength, int titleLength, int subtitleLength)
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateStorefrontHero(
            eyebrowLength == 0 ? null : new string('a', eyebrowLength),
            titleLength == 0 ? null : new string('b', titleLength),
            subtitleLength == 0 ? null : new string('c', subtitleLength), null));
    }

    [Theory]
    [InlineData("ftp://example.test/hero.png")]
    [InlineData("https://")]
    [InlineData("/hero.png")]
    [InlineData("not a url")]
    public void StorefrontHero_rejects_non_http_absolute_image_urls(string url)
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateStorefrontHero(null, null, null, url));
    }

    [Fact]
    public void TrustBadge_defaults_to_disabled_and_accepts_https_url_when_enabled()
    {
        var setting = new SiteSetting();
        Assert.False(setting.TrustBadgeEnabled);
        Assert.Null(setting.TrustBadgeScriptUrl);

        setting.UpdateTrustBadge(true, " https://badge.example.test/widget.js ");

        Assert.True(setting.TrustBadgeEnabled);
        Assert.Equal("https://badge.example.test/widget.js", setting.TrustBadgeScriptUrl);
    }

    [Fact]
    public void TrustBadge_converts_empty_url_to_null_when_disabled()
    {
        var setting = new SiteSetting();
        setting.UpdateTrustBadge(false, "  ");
        Assert.False(setting.TrustBadgeEnabled);
        Assert.Null(setting.TrustBadgeScriptUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("http://badge.example.test/widget.js")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/widget.js")]
    [InlineData("https://")]
    public void TrustBadge_rejects_enabling_without_valid_https_url(string? url)
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateTrustBadge(true, url));
    }

    [Theory]
    [InlineData("http://badge.example.test/widget.js")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/widget.js")]
    [InlineData("https://")]
    public void TrustBadge_rejects_invalid_url_even_when_disabled(string url)
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateTrustBadge(false, url));
    }

    [Fact]
    public void TrustBadge_rejects_url_over_maximum_length()
    {
        var setting = new SiteSetting();

        Assert.Throws<ArgumentException>(() => setting.UpdateTrustBadge(false, "https://example.test/" + new string('a', 2000)));
    }
}
