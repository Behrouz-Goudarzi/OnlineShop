# Project context — OnlineShop

> تنها نقطهٔ ورود AI به این مخزن. اسناد در `docs/` هستند؛ کسب‌وکار در `docs/business/` و فنی در `docs/tech/`.
> جانشین `.ai/PROJECT_CONTEXT.md` و `.opencode/knowledge/` (۲۰۲۶-۱۱-۱۲).

## ۱. شکل راه‌حل
- .NET 10، Modular Monolith (بدون microservice).
- ۱۲ bounded context در `Services/<Name>/<Name>/`: Catalog, Inventory, Orders, Cart, Payments,
  Accounting, Identity, Engagement, Content, Advertising, Shipping, SiteSettings.
- میزبان‌ها: `Presentations/Api` (composition root)، `Presentations/WebApp.React` (:5173، فروشگاه)،
  `Presentations/backoffice.react` (:5174، پنل مدیریت). API محلی: `https://localhost:7126/`.
- مشترک: `Shared/Shared` (seedwork + contracts). پروژه‌های Blazor `Presentations/WebApp`،
  `Presentations/BackOffice` و کتابخانهٔ `Shared/Storefront` حذف شده‌اند.
- تست‌ها: `Tests/Domain.Tests`.

## ۲. قواعد ثابت
- CQRS بدون MediatR؛ handlerهای static، endpoint مستقیماً صدا می‌زند.
- یک vertical slice برای هر عملیات (command/query + handler + validator + endpoint).
- هیچ ProjectReference بین ماژول‌ها؛ همه فقط به `Shared/Shared`.
- ادغام بین ماژول‌ها: contract در `Shared/Shared/Contracts` یا شناسهٔ primitive.
- هر ماژول DbContext و interface محلی خودش را دارد (`ICatalogDbContext`, `IInventoryDbContext`, …).
- invariant در aggregate/value object می‌ماند، نه در endpoint یا validator.
- نام فایل/شناسه/دستور در ترجمه‌ها تغییر نمی‌کند.

## ۳. وضعیت جاری (۲۰۲۶-۱۱-۱۲)
- نقشهٔ contextها: `docs/tech/shared/context-map/context-map.md`.
- ۲۸ تست دامنه سبز.
- شکاف‌های شناخته‌شده (نیازمند تصمیم، نه حدس):
  - `IInventoryReservationService` بدون provider/consumer.
  - هیچ `IDomainEventHandler<>` ثبت نشده؛ رویدادها dispatch می‌شوند و مصرف نمی‌شوند.
  - Content/Advertising/Shipping/SiteSettings پوشهٔ Migrations ندارند.
  - `Presentations/Api/appsettings.Development.json` دیگر credential متنی ندارد؛ ۱۲ connection string و `SigningKey` به user-secrets (`OnlineShop.Api.LocalDevelopment`) منتقل شده‌اند. مقدارها در هیچ سندی تکرار نشوند و کلید/رمز قدیمی که در تاریخچه‌ی git مانده باید rotate شود.

## ۴. نقشهٔ اسناد کسب‌وکار
| موضوع | فایل |
| --- | --- |
| فهرست کامل | `docs/README.md` |
| شاخص کسب‌وکار | `docs/business/README.md` |
| شاخص فنی | `docs/tech/README.md` |
| مرز contextها | `docs/tech/shared/context-map/context-map.md` |
| تصمیم‌های معماری D1–D12 | `docs/tech/shared/architecture-decisions/governing-decisions.md` |
| نقشهٔ ماژول‌ها و ترتیب اجرا | `docs/tech/shared/roadmap/module-map.md`, `docs/tech/shared/roadmap/execution-order.md` |
| نیازمندی‌ها | `docs/business/README.md` |
| استقرار / امنیت / آمادگی تولید | `docs/tech/shared/deployment/deployment.md`, `docs/tech/shared/security/security-setup.md`, `docs/tech/shared/production-readiness/production-readiness.md` |

## ۵. جریان کار AI
- `/task <درخواست>`: ترجمه → انتخاب سطح تحلیل‌گر (۱.۵) → تحلیل و بهینه‌سازی → انتخاب سطح اجرا → تأیید → اجرا → ثبت اجرا (۶.۵) و گزارش فارسی (۷) که هم‌زمان آغاز می‌شوند.
- تنظیمات و مدل‌ها: `.opencode/README-fa-IR.md` و `.opencode/pipeline/models.md`.
- Stage 4 می‌تواند «GapCode manual» را پیشنهاد دهد؛ GapCode یک runtime جداگانه با کیف پول جداست و اجرای Stage 5 در آن دستی است (`.opencode/README-fa-IR.md`).
- دفتر اجراها: فهرست `.opencode/context/LEDGER/index.md`، قرارداد ثبت `.opencode/pipeline/ledger.md`، نویسنده `agents/archivist.md`، خوانندهٔ اول تحلیل‌گر.
- تاریخچهٔ نشست‌ها: `.opencode/context/HISTORY.md` (فقط append).

## ۶. قواعد ضد واگرایی (کار موازی)
- این فایل تنها منبع زمینهٔ AI است؛ در هر تسک بازنویسی نمی‌شود.
- اطلاعات کسب‌وکار فقط در `docs/business/`؛ تنظیمات AI فقط در `.opencode/`.
- هیچ agent موازی این فایل را ویرایش نمی‌کند؛ خروجی کارش در گزارش نهایی و در صورت نیاز `HISTORY.md` می‌نشیند.

## ۷. نقشهٔ مهارت‌های پیاده‌سازی
`skills/dotnet-vertical-slice` فقط router است؛ جزئیات در هشت مهارت تک‌مسئولیتی است:

| مهارت | مسئولیت |
| --- | --- |
| `skills/module-structure-validation` | گیت: ساختار، visibility، Seedwork و Kernel؛ خروجی `PASS` یا `BLOCKED`؛ در حالت `BLOCKED` هیچ مهارت پیاده‌سازی اجرا نمی‌شود |
| `skills/module-scaffold` | ساخت/توسعهٔ ماژول یا سرویس و اتصال endpointهایش به API میزبان به‌عنوان یک اسکوپ |
| `skills/feature-slice` | یک command/query در ماژول؛ در صورت نیاز به provider فقط قرارداد در `Contracts/Features/{FeatureForACL}/` |
| `skills/ef-dbcontext-configuration` | DbContext، interface محلی ماژول و `Persistence/Configurations/{Aggregate}s/` |
| `skills/ef-migration` | فقط `dotnet ef migrations add`؛ `database update` ممنوع |
| `skills/external-provider-acl` | پیاده‌سازی provider در `Infrastructures/ACLs/{ProviderName}`؛ قرارداد را می‌پرسد |
| `skills/exception-handling-pattern` | بدون `try-catch` محلی؛ exception اختصاصی با `ErrorCode`، پیام فارسی و `ThrowIf` |
| `skills/structured-logging` | `ILogger` در اسکوپ مشخص، خروجی stdout، بدون secret |

همهٔ مهارت‌ها اسکن محدود دارند: فقط اسکوپ ذکرشده و مستندات از راه زنجیرهٔ ایندکس خوانده می‌شود. درخواست `refactor` فقط همان اسکوپ را اسکن می‌کند.
