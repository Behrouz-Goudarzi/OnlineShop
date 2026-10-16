# ممیزی UI/UX وب‌اپ (۲۰۲۶-۱۰-۱۶)

## پیام کاربر

UI و UX مربوط به `Presentations/WebApp/WebApp.csproj` بررسی شود، خطاهای احتمالی استخراج و تا حد امکان componentهای قابل‌استفادهٔ مجدد، clean code و best practice پیاده‌سازی شود؛ در صورت مناسب‌بودن Refit استفاده شود.

## کار انجام‌شده

- لینک‌های داخلی فروشگاه از مسیر نسبی به مسیر ریشه‌ای تبدیل شدند تا از صفحات عمیق به URL اشتباه resolve نشوند.
- `StorePageHeader` در `Shared/Storefront/Components/Store/Common` ایجاد و در صفحات Browse، Categories، CategoryProducts، Cart و Checkout استفاده شد.
- فرم Login به فرم semantic با submit، autocomplete، حالت busy، مسیر OTP و پیام خطای قابل‌فهم تبدیل شد.
- ورودی نظر محصول از HTML خام به `SfTextField` و دکمه به `SfButton` تبدیل شد.
- خطای دریافت نظر دیگر صفحهٔ جزئیات محصول را از کار نمی‌اندازد؛ محصول مستقل از سرویس comment نمایش داده می‌شود.
- دکمهٔ جستجو از متن ثابت به `StorefrontText` متصل شد.

## تصمیم معماری

API clientهای فعلی typed، قابل mock/demo، متمرکز روی `HttpClient` و دارای مدیریت خطای سفارشی هستند. Refit در این تغییر اضافه نشد؛ چون برای endpointهای چندقراردادی فعلی، demo implementation و نیازهای cache/header/error handling، abstraction فعلی کم‌هزینه‌تر و شفاف‌تر است.

## بررسی

- `dotnet build Presentations/WebApp/WebApp.csproj --configuration Release --no-restore`: موفق، صفر warning و صفر error.
