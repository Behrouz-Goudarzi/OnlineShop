# SRS-fa-IR.md

> **Software Requirements Specification — فروشگاه آنلاین مواد غذایی (OnlineShop)**  
> زبان سند: فارسی. اصطلاحات تخصصی انگلیسی هنگام اولین استفاده در پرانتبزی آمده‌اند.

---

## فصل ۱: صفحه مشخصات سند

|.Field|مقدار|
|---|---|
|**نام محصول**|OnlineShop — فروشگاه اینترنتی مواد غذایی (حبوبات، ادویه‌جات، لبنیات، نانوخبز، مواد grocery)|
|**نسخه سند**|1.0 (نهایی برای تحلیل)|
|**تاریخ تهیه**|۱۴۰۵/۰۸/۰۱ (تاریخ شمسی) — ۲۰۲۶/۱۰/۲۲|
|**وضعیت سند**|Draft — برای بررسی و تأیید صادراً صادر شده است|
|**دامنه بررسی**|کل Solution OnlineShop شامل ۱۳ سرویس Backend، API सम composition، فروشگاه React (WebApp.React)، BackOffice بلیزور WASM، کتابخانه Storefront، Shared Kernel و تست‌ها|
|**منابع بررسی**|کد منبع C# (417 فایل)، Razor (156 فایل)، Fایل‌های csproj (19)، Migrationهای EF Core، فایل appsettings.json، فایل OnlineShop.slnx، README.md، فایل .opencode/context/PROJECT.md، فایل‌های localization، فایل‌های پیکربندی API، مدل‌های دیتابیس استخراج‌شده از Migrationها|
|**محدودیت‌های تحلیل**|تغییر در کد انجام نشده است؛ فقط بررسی خواندنی. دسترسی به دیتابیسِ испол produced (Production) وجود ندارد. موارد حقوقی/مالیاتی immature هستند و نیازمند راستی‌آزمایی exterior هستند. Some UI pages are demo-only (BackOfficeDemoStore) و persisted نیستند.|
|**مخاطبان سند**|تیم توسعه، تحلیلگر کسب‌وکار، مدیریت محصول، QA، طراح UI/UX، DevOps، مسئول امنیت، صاحب کسب‌وکار|
|**تاریخ آخرین بازبینی**|۱۴۰۵/۰۸/۰۱|

---

## فصل ۲: خلاصه مدیریتی

### ۲.۱ هدف محصول
ایجاد یکPlatform تجارت الکترونیک Materials غذایی که فروش وزنی (بر حسب گرم/کیلوگرم)، تعدادی (عدد) و بسته‌بندی‌شده را در کانال آنلاین پوشش دهد و علاوه بر آن امکان فروش حضوری، مدیریت انبار، حسابداری doublet-entry، تخفیف، کارمزد، حمل‌ونقل و پ neurologist محتوای ingestible فراهم نماید.

### ۲.۲ مسئله کسب‌وکار
بازاری مواد غذایی فله‌ای و بسته‌ای در بازار هدف نیازمند درستی در محاسبه وزن، قیمت و موجودی، ردیابی provenance و مطابقت با مقررات فروش مواد غذایی است. پروژه فعلی مدل دامنه غنی برای کتالـــگ دارد اما goalkeeperهای حیاتی مانند تراکنش پرداخت، بررسی موجودی در زمان سفارش، ansatz فاکتور و Sales POS غایب است.

### ۲.۳ ارزش پیشنهادی
- فروش materials غذایی باूनیت‌های مختلف (گرم، عدد، بسته، پکیج)
- سبد خرید سرور-م kres authoritative (server-authoritative)
- péniszيمقراطی: تخفیف پلکانی و kampanili
- حسابداری doublet-entry (حساب، سند، تراز آزمایشی)
- مدیریت انبار با دفتر حقوق انبار (Stock Ledger) و رسید خرید
- پنل مدیریت (BackOffice) برای کالا، انبار، سفارش، تبلیغات، محتوا و تنظیمات

### ۲.۴ وضعیت فعلی پروژه
- .NET 10، C#، Modular Monolith با Vertical Slice Architecture، CQRS/CQS، Minimal API، Blazor WebAssembly (BackOffice)، React + TypeScript (فروشگاه)
- ۱۳ سرویس Bounded Context: Catalog, Inventory, Accounting, Orders, Payments, Cart, Identity, Engagement, Content, Advertising, Shipping, SiteSettings + Shared Kernel + Storefront UI library
- API sample-only برای بخش‌های Retail (فقط Read محصول و دسته‌بندی فعال است؛ cart/order/payment/address/delivery در Backend endpoint واقعی ندارند، DemoStoreApiClient به جای آن در WebApp بلیزور استفاده می‌شد که اکنون حذف شده است)
- دیتابیس‌های جداگانه SQL Server در هر سرویس (Schema-per-service)
- احراز هویت JWT با Refresh token، نقش‌های Customer/BackOffice/Admin

### ۲.۵ شکاف‌های کلیدی
1. **پرداخت**: فقط PaymentChannel وجود دارد، Transaction/Process دهنده پرداخت غایب است.
2. **موجودی**:Stock Ledger وجود دارد اما Reservation/Release و prevent overselling غایب است.
3. **فاکتور/حسابداری فروش**: Journal doublet-entry وجود دارد اما لینک سفارش→فاکتور→صورتحساب غایب است.
4. **فروش حضوری (POS)**: StockMovementKind.RetailSale تعریف شده اما UI/Workflow فروش حضوری غایب است.
5. **وزن واقعی vs درخواستی**: مدل WeightQuantity وجود دارد اما 워크فلو بازپرداخت اختلاف وزن غایب است.
6. **Skill ambiguous**: قیمت USD vs تومان در UI (hardcoded در Cart و Catalog response).

### ۲.۶ ریسک‌های اصلی
- فروش بیش از موجودی (no inventory reservation)
- تفاوت قیمت بین سبد و پرداخت (no price snapshot at checkout)
- перевод numerary hardcoded "USD" در Cart در حالی که بازار ایران تومان/ریال است
- عدم Idempotency در Callback پرداخت (چون Transaction غایب است)
- عدم Audit Trail در تغییرات قیمت و موجودی

### ۲.۷ تصمیم‌های مهم مورد نیاز
1.DEC-CUR-001: واحد پولی رسمی (تومان یا ریال) و نرخ تبدیل را تعیین کند.
2.DEC-PAY-001: درگاه پرداخت ایران (شاپرک، pepper،نام اختصاری که استفاده شود) را انتخاب کند.
3.DEC-INV-001:Policy رزرو موجودی (سخت وarylاز یا نرم) را تعریف کند.
4.DEC-FIN-001:سطح حسابداری (operational reports vs double-entry GL) را قطعی کند.
5.DEC-LEGAL-001: قوانین displaysه مواد غذایی، فاکتور الکترونیکی و zpief را تأیید کند.

---

### ۴.۸ یکپارچه‌سازی‌ها
- دیتابیس SQL Server (Internal)
- Identity JWT (Internal)
- Payment Gateway: تعریف نشده (فقط PaymentChannel)
- SMS: تعریف نشده (OTP in-memory)
- Shipping Carrier: تعریف نشده (فقط ShippingMethod داخلی)
- ERP/Accounting External: تعریف نشده (فاکتور غایب)

### ۴.۹ زیرساخت‌های موجود
- Serilog (Console) در API.
- Swagger/OpenAPI در Development.
- EF Core Migrations (per service).
- LocalDB در Development، Remote SQL Server (`185.88.152.22`) در Development برای Catalog.
- CORS policy "WebApp" برای پورت‌های localhost مشخص.
- ExceptionHandler مركزی (`ApiExceptionHandler`).

### ۴.۱۰ نقاط نامشخص (Unverified)
1. آیا Migrationهای همه سرویس‌ها در Production اجرا شده‌اند؟
2.�یا Payment Gateway واقعی integrate شده است؟
3. آیا سرویس SMS برای OTP در Production در نظر گرفته شده است؟
4. آیا BackOfficeDemoStore در Production استفاده می‌شود یا فقط Development؟
5. آیا политика رزرو موجودی تعریف شده است؟

---
