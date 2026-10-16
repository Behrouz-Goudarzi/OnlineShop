using OnlineShop.Storefront.Application.State;

namespace OnlineShop.Storefront.Application.Localization;

// Small replaceable UI catalog. Product/category content remains the backend's responsibility.
public sealed class StorefrontText(UserPreferencesService preferences)
{
    private static readonly Dictionary<string, string[]> Translations = new()
    {
        ["Theme"] = ["ظاهر", "Görünüş"],
        ["Light"] = ["روشن", "İşıqlı"],
        ["Dark"] = ["تاریک", "Qaranlıq"],
        ["System"] = ["هماهنگ با سیستم", "Sistem"],
        ["Home"] = ["خانه", "Ana səhifə"],
        ["Explore"] = ["دسته‌بندی‌ها", "Kateqoriyalar"],
        ["Offers"] = ["پیشنهادها", "Təkliflər"],
        ["Saved"] = ["علاقه‌مندی‌ها", "Seçilmişlər"],
        ["Account"] = ["حساب کاربری", "Hesab"],
        ["My basket"] = ["سبد خرید", "Səbətim"],
        ["Your basket"] = ["سبد خرید شما", "Səbətiniz"],
        ["Search"] = ["جستجو", "Axtar"],
        ["Search products"] = ["جستجوی محصولات", "Məhsulları axtar"],
        ["Try again"] = ["تلاش دوباره", "Yenidən cəhd et"],
        ["Remove"] = ["حذف", "Sil"],
        ["Subtotal"] = ["جمع کالاها", "Ara cəm"],
        ["Delivery"] = ["ارسال", "Çatdırılma"],
        ["Discount"] = ["تخفیف", "Endirim"],
        ["Total"] = ["مجموع", "Cəmi"],
        ["Continue to checkout"] = ["ادامه ثبت سفارش", "Sifarişə davam et"],
        ["Place order"] = ["ثبت سفارش", "Sifariş ver"],
        ["Delivery details"] = ["اطلاعات ارسال", "Çatdırılma məlumatları"],
        ["Deliver to"] = ["ارسال به", "Çatdırılma ünvanı"],
        ["Delivery time"] = ["زمان ارسال", "Çatdırılma vaxtı"],
        ["Choose a location"] = ["انتخاب نشانی", "Ünvan seçin"],
        ["Choose a time"] = ["انتخاب زمان", "Vaxt seçin"],
        ["Your orders"] = ["سفارش‌های شما", "Sifarişləriniz"],
        ["Your account"] = ["حساب شما", "Hesabınız"],
        ["View orders"] = ["مشاهده سفارش‌ها", "Sifarişlərə bax"],
        ["Language"] = ["زبان", "Dil"],
        ["View all"] = ["مشاهده همه", "Hamısına bax"],
        ["All categories"] = ["همه دسته‌بندی‌ها", "Bütün kateqoriyalar"],
        ["Fresh favourites"] = ["تازه‌های محبوب", "Təzə sevimlilər"],
        ["Goodness in every aisle"] = ["خرید خوب از هر دسته", "Hər bölmədə yaxşılıq"],
        ["Sort by"] = ["مرتب‌سازی", "Sıralama"],
        ["Name"] = ["نام", "Ad"],
        ["Price: low to high"] = ["قیمت: کم به زیاد", "Qiymət: artan"],
        ["Price: high to low"] = ["قیمت: زیاد به کم", "Qiymət: azalan"],
        ["Previous"] = ["قبلی", "Əvvəlki"],
        ["Next"] = ["بعدی", "Növbəti"],
        ["Nothing here yet"] = ["هنوز چیزی اینجا نیست", "Hələ heç nə yoxdur"],
        ["No products found"] = ["محصولی پیدا نشد", "Məhsul tapılmadı"],
        ["Your basket is waiting"] = ["سبد شما خالی است", "Səbətiniz boşdur"],
        ["Explore the store"] = ["مشاهده فروشگاه", "Mağazanı kəşf et"],
        ["Everyday essentials."] = ["نیازهای هر روز.", "Gündəlik ehtiyaclar."],
        ["Extraordinary freshness."] = ["تازگی بی‌نظیر.", "Fövqəladə təravət."],
        ["Fill your basket"] = ["سبدت را پر کن", "Səbətinizi doldurun"],
        ["Fresh to your door"] = ["تازه تا در خانه", "Təzə, qapınıza qədər"],
        ["Choose delivery location"] = ["انتخاب نشانی ارسال", "Çatdırılma ünvanını seçin"]
    };
    public string this[string key] => Translations.TryGetValue(key, out var values)
        ? preferences.Culture.TwoLetterISOLanguageName switch { "fa" => values[0], "en" => key, _ => key }
        : key;
}
