using OnlineShop.Storefront.Components.Admin;
namespace BackOffice.Layout;
public static class AdminNavigation {
    public static readonly AdminNavItem[] Items = [
        new("نمای کلی","/","dashboard","فضای کار"),
        new("محصولات","products","package","فضای کار"),
        new("دسته‌بندی‌ها","categories","grid","فضای کار"),
        new("سفارش‌ها","orders","receipt","فضای کار"),
        new("مشتریان","customers","users","فضای کار"),
        new("نظرات کاربران","comments","message","فضای کار"),
        new("پیام‌های تماس","contact-messages","message","فضای کار"),
        new("محتوا و صفحات","content","file-text","مدیریت"),
        new("استوری‌های آشپزی","stories","play","مدیریت"),
        new("تبلیغات","advertising","megaphone","مدیریت"),
        new("موجودی انبار","inventory","warehouse","عملیات"),
        new("ارسال و تحویل","shipping","truck","عملیات"),
        new("حسابداری","accounting","calculator","عملیات"),
        new("گزارش‌ها","reports","chart","عملیات"),
        new("تنظیمات","settings","settings","مدیریت"),
        new("اجزای قالب","components","layers","مدیریت")];
}
