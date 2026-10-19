# TASK-SEC-002 — الزام secret خارجی برای JWT signing key

## پیام کاربر

TASK-SEC-002 — حذف JWT signing key پیش‌فرض و الزام secret امن

هدف کاربر این است که Production بدون secret امن startup نکند، کلید از source کنترل‌شده خارج باشد، تنظیمات Development و Production جدا باشند و مقدار واقعی secret در فایل یا خروجی ثبت نشود.

## پاسخ و تغییرات

کلید signing از `Presentations/Api/appsettings.json` حذف شد. مقدار آزمایشی فقط در `appsettings.Development.json` قرار دارد و `IdentityRegistration` در محیط‌های غیر Development نبودن کلید، کوتاه‌بودن آن یا استفاده از مقدار Development را با خطای startup رد می‌کند.

صدور JWT در `AuthEndpoints` اکنون همان resolver اعتبارسنجی‌شدهٔ Identity را مصرف می‌کند تا مسیر صدور و پذیرش تنظیمات متفاوت نداشته باشند. secret واقعی در این گزارش درج نشده است.
