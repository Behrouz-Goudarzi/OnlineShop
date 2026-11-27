using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.SiteSettings.Domain;
using OnlineShop.Services.SiteSettings.Persistence;

namespace OnlineShop.Services.SiteSettings.Seeding;

/// <summary>
/// Fills the storefront copy that ships with the shop: the about landing page, the contact page,
/// the rules page and the default SEO metadata. Values an editor has already changed are kept.
/// </summary>
public static class SiteSettingsStorefrontSeeder
{
    private const string PlaceholderMarker = "این متن جایگزین است";

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<SiteSettingsDbContext>();
        var setting = await db.Settings.FirstOrDefaultAsync(cancellationToken);
        if (setting is null)
        {
            setting = new SiteSetting();
            db.Settings.Add(setting);
        }

        if (IsEmpty(setting.SiteDescription) || setting.SiteDescription == "فروشگاه آنلاین شما")
        {
            setting.UpdateIdentity(setting.SiteName,
                "حبوبات، خواربار، خشکبار و ادویه‌جات تازه با فروش گرمی و کیلویی و ارسال به سراسر ایران.",
                setting.LogoUrl, setting.FaviconUrl);
        }

        if (IsEmpty(setting.DefaultTitle))
        {
            setting.UpdateSeo(
                "حبوبات و خواربار تازه | خرید آنلاین حبوبات، خشکبار و ادویه",
                "خرید آنلاین حبوبات، خواربار، خشکبار و ادویه‌جات با قیمت شفاف هر کیلو، فروش گرمی و کیلویی و ارسال به سراسر ایران.",
                "حبوبات, خشکبار, ادویه جات, خواربار, خرید آنلاین, زعفران, پسته, عدس, برنج",
                setting.CanonicalBaseUrl, setting.OpenGraphImageUrl, setting.TwitterHandle);
        }

        var needsAbout = IsEmpty(setting.AboutBody);
        var needsContact = IsEmpty(setting.ContactPageContent) || setting.ContactPageContent!.Contains(PlaceholderMarker);
        var needsRules = IsEmpty(setting.RulesPageContent) || setting.RulesPageContent!.Contains(PlaceholderMarker);
        if (needsAbout || needsContact || needsRules)
        {
            setting.UpdateStorefrontPages(
                needsAbout ? "دربارهٔ ما" : setting.AboutTitle,
                needsAbout
                    ? "حبوبات، خشکبار و ادویه‌های تازه را با وزن دقیق و قیمت شفاف به آشپزخانهٔ شما می‌رسانیم."
                    : setting.AboutSubtitle,
                needsAbout ? setting.AboutHeroImageUrl ?? "/Uploads/seed/category-khavar-o-bar.svg" : setting.AboutHeroImageUrl,
                needsAbout ? AboutBody : setting.AboutBody,
                needsAbout ? AboutHighlights : setting.AboutHighlights,
                setting.ContactPageTitle ?? "تماس با ما",
                needsContact ? ContactBody : setting.ContactPageContent,
                setting.RulesPageTitle ?? "قوانین و مقررات",
                needsRules ? RulesBody : setting.RulesPageContent);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static bool IsEmpty(string? value) => string.IsNullOrWhiteSpace(value);

    private const string AboutBody =
        """
        <p>فروشگاه ما از یک ایدهٔ ساده شروع شد: خرید حبوبات، خشکبار و ادویه نباید حدس و گمان داشته باشد. هر کیلو باید همان چیزی باشد که می‌بینید، با قیمتی که از قبل می‌دانید.</p>
        <h2>از منبع تا بسته‌بندی</h2>
        <p>حبوبات و خشکبار را از کشاورزان و عمده‌فروش‌های شناخته‌شده تهیه می‌کنیم، پیش از بسته‌بندی نمونه‌ها را از نظر بو، رنگ، اندازهٔ دانه و میزان ناخالصی بررسی می‌کنیم و بسته‌ها را در بسته‌بندی محافظ می‌فرستیم.</p>
        <h2>چرا گرمی می‌فروشیم؟</h2>
        <p>چون هر آشپزخانه اندازهٔ خودش را دارد. می‌توانید ۲۵۰ گرم زعفران یا ۵ کیلو عدس سفارش دهید؛ قیمت بر پایهٔ هر کیلو محاسبه می‌شود و جمع سبد پیش از پرداخت کامل مشخص است.</p>
        <h2>پکیج‌های مواد اولیه</h2>
        <p>برای غذاهایی مثل قورمه‌سبزی، آش رشته و زرشک پلو، همهٔ مواد لازم را در یک پکیج آماده کرده‌ایم تا خرید قلم‌به‌قلم را حذف کنیم و هیچ ماده‌ای جا نیفتد.</p>
        """;

    private const string AboutHighlights =
        """
        🌾|انتخاب از منبع|حبوبات و خشکبار از کشاورز و عمده‌فروش معتبر، با بررسی نمونه پیش از بسته‌بندی.
        ⚖️|فروش گرمی و کیلویی|هر مقدار که لازم دارید؛ قیمت بر پایهٔ هر کیلو و وزن دقیق محاسبه می‌شود.
        🚚|ارسال محافظت‌شده|بسته‌بندی مقاوم و ارسال به سراسر ایران.
        🔎|قیمت شفاف|قیمت هر کیلو، وزن و جمع سبد پیش از پرداخت کامل مشخص است.
        """;

    private const string ContactBody =
        """
        <p>برای پیگیری سفارش، مشاورهٔ خرید یا اعلام هر مشکل، از فرم «ارتباط با ما» در همین صفحه پیام بگذارید. پیام شما در پنل پشتیبانی ثبت می‌شود و به‌ترتیب بررسی می‌شود.</p>
        <h2>پیش از تماس</h2>
        <ul>
          <li>شمارهٔ سفارش را آماده داشته باشید تا پیگیری سریع‌تر انجام شود.</li>
          <li>برای تغییر آدرس یا زمان تحویل، تا پیش از ارسال سفارش با ما تماس بگیرید.</li>
          <li>برای سؤال دربارهٔ وزن، موجودی یا قیمت هر کالا، نام دقیق محصول را بنویسید.</li>
        </ul>
        <p>ساعات پاسخ‌گویی: شنبه تا پنجشنبه، ۹ تا ۱۷.</p>
        """;

    private const string RulesBody =
        """
        <h2>ثبت سفارش و پرداخت</h2>
        <p>قیمت کالاهای وزنی بر پایهٔ هر کیلوگرم محاسبه می‌شود و مبلغ نهایی بر اساس وزن انتخابی شما در سبد خرید مشخص می‌شود. ثبت سفارش پس از تأیید پرداخت نهایی می‌شود.</p>
        <h2>ارسال</h2>
        <p>روش‌های ارسال مجاز برای هر منطقه پس از انتخاب نشانی نمایش داده می‌شود. زمان تحویل به بازهٔ انتخابی و ظرفیت همان بازه بستگی دارد.</p>
        <h2>مرجوعی</h2>
        <p>اگر کالا با توضیحات یا وزن اعلام‌شده تفاوت داشت، تا ۴۸ ساعت پس از تحویل با پشتیبانی تماس بگیرید. مواد غذایی باز‌شده تنها در صورت مغایرت قابل بررسی است.</p>
        """;
}
