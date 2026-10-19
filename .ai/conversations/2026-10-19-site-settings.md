# تنظیمات سایت در BackOffice و WebApp

## کاربر
تنظیمات سایت تنظیمات متا اسکریپت ها تنظیمات .... رو در بک آفیس و webapp اعمال کن اگه نیاز به تغییرات در دیتابیس است تغییر بده

## دستیار
ساختار فعلی بررسی شد؛ صفحهٔ Settings فقط دادهٔ نمایشی حافظه‌ای داشت. قابلیت تنظیمات سایت به‌صورت bounded context مستقل با persistence، API، صفحهٔ BackOffice و مصرف در WebApp پیاده‌سازی شد.

## نتیجه
- تنظیمات عمومی، SEO/meta، Open Graph/Twitter، لوگو/فاوآیکن، شبکه‌های اجتماعی، تماس، اسکریپت‌های head/body و حالت نگهداری اضافه شد.
- API عمومی `GET /api/site-settings` و API مدیریتی محافظت‌شدهٔ `GET/PUT /api/admin/site-settings` اضافه شد.
- migration `InitialSiteSettings` روی دیتابیس `OnlineShopSiteSettings` ساخته و اعمال شد.
- صفحهٔ `/settings` در BackOffice از API واقعی استفاده می‌کند و دیگر متن «نمایشی/با reload پاک می‌شود» ندارد.
- WebApp تنظیمات عمومی را در layout دریافت می‌کند و meta/link/scriptهای فعال را در خروجی قرار می‌دهد.
- buildهای API، BackOffice و WebApp موفق شدند؛ هشدارهای موجود آسیب‌پذیری پکیج `System.Security.Cryptography.Pkcs` مربوط به پروژه‌های قبلی باقی است.
