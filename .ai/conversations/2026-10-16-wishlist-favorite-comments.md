# پیاده‌سازی Wishlist، Favorite و Comment

## کاربر

Wishlist , favorite , comment رو پیاده کن در بک اند و  هر دو ui

## دستیار

بررسی اولیه نشان داد Wishlist در UI قرارداد کلاینت دارد اما endpoint durable در بک‌اند ندارد و Comment هنوز پیاده‌سازی نشده است. برای هر دو میزبان WebApp و BackOffice، تعاملات مشتری به‌صورت یک bounded context مستقل با ذخیره‌سازی SQL، endpointهای احراز هویت‌شده و moderation نظرها اضافه می‌شود.

## نتیجه

bounded context مستقل Engagement، مدل‌های Favorite و ProductComment، migration `InitialEngagement` و database `OnlineShopEngagement` اضافه شد. Wishlist و alias Favorites، ثبت/خواندن نظر و moderation ادمین در API فعال شد. WebApp کارت/صفحهٔ محصول و صفحهٔ Wishlist را به API واقعی متصل می‌کند و BackOffice صفحهٔ `/comments` برای تأیید یا مخفی‌کردن نظرها دارد.

## اعتبارسنجی

`dotnet build OnlineShop.slnx --no-restore` موفق شد. اجرای تست‌های موجود ۵ شکست قدیمی/نامرتبط در HtmlRenderer و registration/culture نشان داد؛ تغییرات جدید build بدون خطا هستند.
