# BackOffice glass/neon admin — 2026-10-15

## User
قالب ادمین مربوط به فروشگاه رو ایجاد کن در @Presentations/BackOffice/BackOffice.csproj بر اساس فریم ورک @Shared/Storefront/Storefront.csproj و تمام آیتم هاش رو گلس و نئون در نظر بگیر و کامپوننت های مورد نیاز در سطح ادمین رو در پوشه Admin در @storefront در پوشه کامپوننت قرار بده بقیه شرایط مثل قالب باشه

## Assistant
قالب BackOffice را به‌عنوان میزبان جدا و با استفاده از Storefront می‌سازم. کامپوننت‌های قابل استفادهٔ مجدد ادمین در `Shared/Storefront/Components/Admin` می‌مانند و صفحه‌ها و داده‌های نمونه داخل BackOffice قرار می‌گیرند؛ با گلس و نئون، تم روشن/تاریک، بدون بردر و حرکت‌های آرام.

## Assistant
اجزای مشترک ادمین—پوسته، سایدبار، کارت آمار، پنل، جدول، فیلتر و نمایش وضعیت—در پوشهٔ `Components/Admin` اضافه شدند. صفحه‌های داشبورد، محصولات، سفارش‌ها، مشتریان، موجودی، گزارش‌ها و تنظیمات را در BackOffice به این اجزا متصل می‌کنم؛ داده‌ها فعلاً نمایشی‌اند.

## Assistant
قالب ادمین با هشت صفحهٔ کاربردی بیلد شد. جست‌وجو و فیلتر، فرم محصول، جزئیات سفارش و اصلاح موجودی روی داده‌های نمایشی کار می‌کنند. اکنون پوستهٔ شروع برنامه، پالت نئون نمودارها و آزمون‌های BackOffice را تکمیل می‌کنم.

## Assistant
هر هشت صفحهٔ ادمین با آزمون رندر بررسی شدند و ۵۷ تست .NET موفق بود. رنگ‌های نئون نمودارها هم به پوستهٔ ادمین متصل شدند. بررسی نهایی کش آفلاین و مستندات باقی مانده است؛ تغییرات داده‌ها فعلاً نمایشی‌اند و با بارگذاری مجدد پاک می‌شوند.

## Assistant
خروجی Release ادمین منتشر شد و ۲۱ تست JavaScript هم موفق بود. کش ادمین از فروشگاه جداست و درخواست‌های API یا دارای Authorization را ذخیره نمی‌کند. بررسی ظاهری در مرورگر هنوز انجام نشده، چون اتصال Chrome برقرار نیست.

## Implementation and validation
- Added 14 generic Admin components to Shared/Storefront/Components/Admin, plus scoped opt-in glass/neon admin.css. Existing UI primitives are reused. Shared components contain no host data or routes.
- BackOffice references Storefront, with eight host-owned pages, responsive RTL shell, light/dark/system theme, slow motion, client-side grids, neon SVG charts, forms/dialogs/drawers and demo feedback.
- Host-only fixture store validates product, inventory, order status and settings changes. Changes are in-memory and reset on reload. No real API/authentication/authorization implemented.
- Added host branding/bootstrap, scoped published shell worker, manifest/offline page and docs. Added BackOffice to solution. Completed earlier WebApp/framework separation.
- Release BackOffice build: zero warnings/errors. Final `dotnet test Tests/Storefront.Tests/Storefront.Tests.csproj -c Release`: 57 passed; compiles both hosts and framework. Node UI/theme/storefront-worker/admin-worker: 21 passed. Release BackOffice publish succeeded; optional wasm-tools optimization unavailable. Published asset manifest includes admin CSS/theme module/icon.
- Chrome connection unavailable; no real visual/browser interaction QA claimed. Existing unrelated backend edits preserved; no commits or remote changes.

## Assistant — final
قالب ادمین در BackOffice ساخته شد: گلس و نئون، فارسی/RTL، واکنش‌گرا، تم روشن/تاریک/سیستم، کنترل‌های بدون بردر و موشن آرام.

۱۴ کامپوننت مشترک در Shared/Storefront/Components/Admin قرار گرفت. هشت صفحهٔ داشبورد، محصولات، سفارش‌ها، مشتریان، موجودی، گزارش‌ها، تنظیمات و نمونه‌ها در BackOffice هستند.

بیلد و Publish Release موفق؛ ۵۷ تست .NET و ۲۱ تست JavaScript پاس شدند. داده‌ها نمایشی‌اند و اتصال API و احراز هویت هنوز اضافه نشده. بررسی ظاهری مرورگر به‌دلیل قطع اتصال Chrome انجام نشد.

اجرا: dotnet run --project Presentations/BackOffice --launch-profile http
