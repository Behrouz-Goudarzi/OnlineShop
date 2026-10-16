# جداسازی Catalog از provider و concerns میزبان — 2026-10-15

> آرشیو یک طرح میانی superseded است؛ در معماری نهایی Migration و DbContext داخل پروژه‌ی Catalog هستند. به `.ai/PROJECT_CONTEXT.md` مراجعه شود.

## گفت‌وگو

**کاربر:** سرویس ها تا حد امکان باید مستقل باشند و فقط از طریق رجیستریشن به ساختار دیگر اضافه میشه و تنطیمات مربوز به دیتا بیس در resgistration قرار می گیرد و اکسپشن لاگ و پکیج هایی که نیاز نیست سرویس بدونه نباید در این پروژه اد بشه می تونه بره در Api اد بشه

**دستیار:** درست می‌فرمایید؛ API باید composition root باشد و سرویس Catalog فقط قرارداد ثبت و منطق لازم خودش را ارائه کند. وابستگی‌های provider دیتابیس، EF Design، exception middleware و logging را از لایه‌ی سرویس/Shared جدا می‌کنم و تنظیمات DbContext را از Registration API به Catalog می‌دهم. اول وابستگی‌های فعلی را هدفمند بررسی می‌کنم تا فقط موارد واقعاً لازم جابه‌جا شوند.

**دستیار (طرح میانی superseded):** یک نکته‌ی معماری پیدا شد: نگه‌داشتن Migrationهای SQL Server در اسمبلی Catalog باعث می‌شود خود سرویس به provider وابسته شود؛ لینک‌کردن همان فایل‌ها به API هم مرز وابستگی را برعکس می‌کند. برای رعایت استقلال، provider و Migrationها را به پروژه‌ی adapter مستقل `Catalog.Persistence.SqlServer` منتقل می‌کنم؛ API آن را فقط از طریق Registration مصرف می‌کند و Catalog provider-agnostic می‌ماند.

**کاربر:** The server restarted while you were working. Continue from where you left off without repeating completed work.

**دستیار — نتیجه‌ی تاریخی superseded:** Catalog اصلی به SQL Server، Serilog و EF Design وابسته نیست. تنظیمات connection string در API Registration است؛ SQL Server provider و Migrationها در پروژه‌ی adapter مستقل `Catalog.Persistence.SqlServer` هستند؛ exception handling و Serilog در API هستند. Program سرویس‌ها و endpointها را از API Registration اضافه می‌کند. DbContext از startup project API با EF tooling پیش‌فرض پیدا می‌شود، بدون `IDesignTimeDbContextFactory`.

**دستیار — بررسی:** Build کل Solution موفق شد. `dotnet ef dbcontext info` provider/assembly migration را تأیید کرد و `has-pending-model-changes` اعلام کرد مدل با migration همگام است.

**یادداشت اصلاح بعدی:** کاربر خواست DbContext و تمام Migrationها در `Services/Catalog/Catalog/Catalog.csproj` و `Catalog/Persistence` باشند و خود Catalog Registration، DbContext را ثبت کند. ساختار فعلی بر همین مبنا اصلاح شد؛ شرح در `2026-10-15-catalog-persistence-boundary.md` است.

**وضعیت:** پیشنهاد `Catalog.Persistence.SqlServer` در این گفت‌وگو superseded شد؛ این پروژه در ساختار نهایی وجود ندارد. تنها مسیر معتبر Migrationها `Services/Catalog/Catalog/Persistence/Migrations` است.
