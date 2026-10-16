# تنظیم EF Design-time از appsettings — 2026-10-15

> آرشیو مراحل کار؛ برای وضعیت نهایی DI و مسیرها به `.ai/PROJECT_CONTEXT.md` مراجعه شود.

## گفت‌وگو

**کاربر:** از appsetting استفاده کن برای کانکشن استرینگ و IDesignTimeDbContextFactory این رو مشه پیاده سازی نکنی از همون پیشفرض استفاده بشه

**دستیار:** بله؛ Factory اختصاصی را حذف می‌کنم و طراحی زمان اجرا را به روش پیش‌فرض EF واگذار می‌کنم. ابتدا `appsettings`های موجود و نحوه‌ی رجیسترشدن Catalog در API را بررسی می‌کنم تا connection string فقط از تنظیمات برنامه خوانده شود و برای ساخت migration به Factory نیاز نباشد.

**کاربر:** The previous response was interrupted. Continue from where you left off without repeating completed content.

**دستیار:** پیش‌فرض EF به‌درستی از startup project استفاده می‌کند، اما ابزار نیاز دارد پکیج `Microsoft.EntityFrameworkCore.Design` روی همان startup project (API) باشد. منتقلش می‌کنم به API؛ Factory حذف شده و connection string در `appsettings.json` است.

**دستیار — نتیجه:** `CatalogDesignTimeDbContextFactory` حذف شد. connection string با کلید `ConnectionStrings:Catalog` در `Presentations/Api/appsettings.json` تنظیم شد؛ API به Catalog reference می‌دهد و `CatalogDbContext` را با SQL Server ثبت می‌کند. EF Tools با startup project پیش‌فرض API DbContext را پیدا می‌کند؛ `dotnet ef dbcontext info` provider و connection را تأیید کرد و `has-pending-model-changes` گفت migration با مدل همگام است.

**تصحیح نهایی:** API فقط تنظیمات را به `Catalog.Registration.AddCatalogPersistence` می‌دهد؛ خود Catalog Registration، DbContext را ثبت می‌کند. DbContext و Migrationها هر دو در پروژه‌ی `Catalog.csproj` هستند.

**دستیار — بررسی:** Build کل Solution موفق است؛ تنها warning قبلی `Microsoft.OpenApi` در API باقی مانده.
