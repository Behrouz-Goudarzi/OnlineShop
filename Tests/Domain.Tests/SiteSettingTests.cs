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
}
