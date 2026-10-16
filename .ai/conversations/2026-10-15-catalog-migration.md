# Migration اولیه‌ی Catalog — 2026-10-15

> این فایل آرشیو مرحله‌های کار است؛ پیشنهادهای superseded در ادامه حفظ شده‌اند. وضعیت معتبر فعلی فقط در `.ai/PROJECT_CONTEXT.md` است.

## گفت‌وگو

**کاربر:** مایگریشن رو در پوشه PERSISTENCE ایجاد کن

**دستیار:** ابتدا provider دیتابیس و وضعیت EF tooling پروژه را بررسی می‌کنم؛ بعد migration را در مسیر `Catalog/Persistence/Migrations` می‌سازم تا با ساختار فعلی سازگار باشد.

**دستیار:** در تنظیمات فعلی هیچ provider دیتابیسی تعریف نشده؛ EF Core migration به provider وابسته است، پس ساختن آن بدون انتخاب SQL Server یا PostgreSQL می‌تواند migration نامناسبی بسازد. کدام provider مدنظر شماست؟

**کاربر:** SQL Server (Recommended)

**دستیار:** Migration generation ابتدا دو مورد در EF mapping پیدا کرد: FKهای shadow باید با کلید Strongly Typed محصول سازگار باشند و مجموعه‌ی Discount Tier نباید پارامتر constructor قابل bind داشته باشد. این mappingها اصلاح شدند و migration تولید شد.

**دستیار — نتیجه‌ی تاریخی (بخش Factory superseded شد):** migration اولیه‌ی `InitialCatalog` در `Services/Catalog/Catalog/Persistence/Migrations` ایجاد شد. `CatalogDesignTimeDbContextFactory` از `ONLINE_SHOP_CATALOG_CONNECTION` استفاده می‌کند و در نبود آن LocalDB توسعه را انتخاب می‌کند. EF Core و ابزار محلی `dotnet-ef` روی نسخه‌ی `10.0.13` هماهنگ شدند؛ Build پروژه‌ی Catalog موفق است.

**یادداشت اصلاح بعدی:** در کار بعدی بنا به درخواست کاربر، Factory اختصاصی حذف و تنظیم اتصال به `ConnectionStrings:Catalog` در API appsettings منتقل شد؛ روش پیش‌فرض EF با startup project API استفاده می‌شود. جزئیات در `2026-10-15-catalog-appsettings-ef-design.md` است.

**یادداشت تاریخی superseded:** Migrationها مدتی به `Catalog.Persistence.SqlServer` منتقل شدند، سپس طبق اصلاح صریح کاربر به `Services/Catalog/Catalog/Persistence/Migrations` بازگشتند؛ هیچ مسیر adapter در معماری نهایی نیست.

## تغییرات

- SQL Server provider و EF Design package به Catalog اضافه شدند.
- migration و Model Snapshot برای محصولات، تصاویر، قیمت‌گذاری، تاریخچه قیمت، Discount Policy، Bundle و Discount Tier ساخته شدند.
- Local tool manifest در `.config/dotnet-tools.json` برای `dotnet-ef` اضافه شد.
