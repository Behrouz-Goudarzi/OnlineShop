# ماتریس دسترسی نقش‌ها

نقش‌ها از claim توکن خوانده می‌شوند: `Admin`، `BackOffice`، `Warehouse`، `Customer`.
منبع سرور: `Services/Identity/Identity/IdentityRegistration.cs` (سیاست‌ها) و
`Registration.cs` هر ماژول (`MapGroup(...).RequireAuthorization(...)`).
منبع کلاینت: `Presentations/backoffice.react/src/auth/permissions.ts`.

## سیاست‌های سرور

| سیاست | نقش‌های مجاز |
| --- | --- |
| `BackOffice` | `Admin`, `BackOffice` |
| `Warehouse` | `Admin`, `BackOffice`, `Warehouse` |
| `Customer` | هر کاربر احراز هویت‌شده |
| `CustomerOrBackOffice` | `Customer`, `Admin`, `BackOffice` |
| `AdminOnly` | `Admin` |
| FallbackPolicy | هر کاربر احراز هویت‌شده |

## ماتریس صفحه‌ها (پنل مدیریت)

| صفحه | مسیر | Admin | BackOffice | Warehouse |
| --- | --- | --- | --- | --- |
| نمای کلی | `/` | ✔ | ✔ | ✘ |
| محصولات و دسته‌ها | `/catalog` | ✔ | ✔ | ✘ |
| سفارش‌ها | `/orders` | ✔ | ✔ | ✘ |
| کاربران | `/customers` | ✔ | ✔ | ✘ |
| انبار | `/inventory` | ✔ | ✔ | ✔ |
| حسابداری | `/accounting` | ✔ | ✔ | ✘ |
| پرداخت‌ها | `/payments` | ✔ | ✔ | ✘ |
| محتوا و استوری | `/content` | ✔ | ✔ | ✘ |
| نظرات و پیام‌ها | `/engagement` | ✔ | ✔ | ✘ |
| تبلیغات | `/advertising` | ✔ | ✔ | ✘ |
| ارسال و تحویل | `/shipping` | ✔ | ✔ | ✘ |
| گزارش‌ها | `/reports` | ✔ | ✔ | ✘ |
| تنظیمات | `/settings` | ✔ | ✔ | ✘ |
| راهنمای ظاهر | `/style-guide` | ✔ | ✔ | ✘ |
| حساب من | `/account` | ✔ | ✔ | ✔ |

## ماتریس endpointها

| گروه endpoint | سیاست | نکته |
| --- | --- | --- |
| `POST/PUT/PATCH/DELETE /api/catalog/**` | `BackOffice` | نوشتن کاتالوگ |
| `GET /api/catalog/**`, `GET /api/admin/catalog/**` | عمومی / `Warehouse` | خواندن عمومی و انتخاب محصول در انبار |
| `/api/inventory/**` | `Warehouse` | ورود و خروج موجودی |
| `/api/accounting/**` | `BackOffice` | دفاتر و اسناد |
| `/api/payments/channels` (نوشتن) | `BackOffice` | کانال‌های پرداخت |
| `/api/payments/channels/active` | احراز هویت‌شده | باید با پیاده‌سازی پرداخت مهمان بازبینی شود |
| `/api/orders` (GET/POST) | `CustomerOrBackOffice` | فیلتر مالکیت در handler |
| `PUT /api/orders/{id}/status` | `BackOffice` | تغییر وضعیت |
| `/api/admin/content/**`, `/api/admin/stories/**` | `BackOffice` | محتوا |
| `/api/admin/advertising/**` | `BackOffice` | تبلیغات |
| `/api/admin/shipping/**` | `BackOffice` | ارسال |
| `/api/admin/site-settings` (PUT) | `AdminOnly` | تنظیمات حساس |
| `/api/admin/site-settings` (GET) | `BackOffice` | خواندن تنظیمات |
| `/api/admin/uploads/**` | `BackOffice` | آپلود فایل |
| `/api/wishlist`, `/api/favorites` | `Customer` | فقط دادهٔ کاربر جاری |
| `POST /api/products/{id}/comments` | `Customer` | ثبت نظر |
| `/api/admin/comments`, `/api/admin/contact/messages` | `BackOffice` | مدیریت |

## قاعدهٔ اجرا در کلاینت

کلاینت فقط برای تجربهٔ کاربر دکمه‌ها را پنهان یا غیرفعال می‌کند. تصمیم نهایی همیشه با API است؛
هر endpoint باید سیاست صریح داشته باشد و به FallbackPolicy تکیه نکند مگر برای مسیرهایی که
عمداً فقط «ورود لازم است».

## شکاف فعلی

`GET /api/payments/channels/active` سیاست صریح ندارد. امروز بی‌خطر است چون سفارش مهمان وجود ندارد،
اما پیش از افزودن پرداخت مهمان باید `AllowAnonymous` یا سیاست مناسب بگیرد.
