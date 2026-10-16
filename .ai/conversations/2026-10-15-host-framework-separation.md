# Host/framework separation — 2026-10-15

## User
موارد استفاده در @Presentations/WebApp/WebApp.csproj قرار بگیره و موارد مربوط به فریم وورک مانند کامپوننت ها در @Shared/Storefront/Storefront.csproj بماند این جدا سازی باعث reuseablity بیستر می شود

## Assistant
نمونه‌ها و صفحه‌های مصرف‌کننده را به WebApp منتقل می‌کنم تا Storefront فقط کد قابل استفادهٔ مجدد فریم‌ورک را نگه دارد. بعد مسیرها و وابستگی‌ها را بررسی و بیلد می‌کنم.

## Assistant
علاوه بر گالری، صفحه‌های فروشگاه، داده‌های نمایشی و تصویرهای نمونه هم موارد مصرف هستند؛ آن‌ها را به WebApp منتقل می‌کنم. کامپوننت‌ها، قراردادها، state و استایل‌های مشترک در Storefront می‌مانند و انتخاب API نمایشی در میزبان انجام می‌شود.

## Assistant
انتقال فایل‌ها انجام شد. مسیریابی اکنون از اسمبلی WebApp خوانده می‌شود و Storefront دیگر به داده‌ها و گزینهٔ API نمایشی وابسته نیست؛ میزبان پیاده‌سازی مورد نیازش را به کتابخانه معرفی می‌کند. بیلد و آزمون‌ها در حال بررسی این جداسازی‌اند.

## Continuation
User requested BackOffice while this task was active; visible continuation is preserved in `2026-10-15-backoffice-glass-neon.md`.

## Outcome and verification
Moved 11 routed pages, gallery CSS, demo API provider and eight fixture images into WebApp. Router uses only the host assembly. Host-only WebAppOptions/registration chooses custom demo interfaces through AddStorefront's optional callback. Shared UI/Store components, state, API contracts and common styles stay in Storefront. Updated consumption docs/tests and preserved concurrent Components/Store namespace changes.
Initial Release test run passed 44 tests; final combined run passed 57 .NET tests including new architecture isolation checks and compiled both hosts. No branch, commit or remote operations performed.
