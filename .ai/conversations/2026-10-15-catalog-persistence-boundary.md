# مرزبندی نهایی Catalog Persistence — 2026-10-15

## گفت‌وگو

**کاربر:** نه اشتباه انجام دادی @Services/Catalog\ مستقل باشه اما مایگریشن تو خودش باشه و تو رجیستر خودش اد کانتکست بکنه

**دستیار:** متوجه شدم که هدف استقلال، خود پوشه‌ی `Services/Catalog` است؛ نه انتقال migrationها به API. بررسی می‌کنم ساختار فعلی را با مسیر مدنظر شما تطبیق بدهم تا Migration و ثبت `CatalogDbContext` در محدوده‌ی سرویس Catalog باشند و API صرفاً از Registration آن استفاده کند.

**کاربر:** داری اشتباه می زنی همش گفتم تو پروژه `Services/Catalog/Catalog/Catalog.csproj` بگیره تمام مایگرشن و اد کانتکست درون خودش باشه و پکیج های خارجی که لازم نیست تو api اد بشوند که سرویس های دیگهه هم اد میشن رجیستر های تکراری ایجاد نکنه مثه اکسپشن هندلر که همه سرویس ها ازش استفاده می کنن

**ضمیمه‌ی کاربر (`Catalog.csproj`):** فایل نمونه فقط `Microsoft.AspNetCore.App`، FluentValidation و `Microsoft.EntityFrameworkCore` را به‌صورت مستقیم reference می‌کند و migration/DbContext را در همین پروژه می‌خواهد.

**دستیار (طرح میانیِ اشتباه که اصلاح شد):** اصلاح دقیق را این‌طور اعمال می‌کنم: `Services/Catalog` میزبان دو پروژه‌ی مستقل است؛ `Catalog` برای featureها و دامنه، و `Catalog.Persistence.SqlServer` برای DbContext، کانفیگ‌های EF، Migrationها و Registration دیتابیس. Registration خود adapter، DbContext را اضافه می‌کند؛ API فقط connection string را می‌دهد و Registrationها را فراخوانی می‌کند.

**دستیار — نتیجه:** مطابق اصلاح صریح کاربر، DbContext، کانفیگ EF و تمام Migrationها در پروژه‌ی `Services/Catalog/Catalog/Catalog.csproj` و `Catalog/Persistence` قرار گرفتند. `Catalog.Registration.AddCatalogPersistence`، DbContext را ثبت می‌کند و API connection string را از appsettings به آن می‌دهد. Provider referenceهای موردنیاز Migrationها `PrivateAssets=all` هستند تا به سایر سرویس‌ها منتقل نشوند. Exception handling و Serilog فقط یک‌بار در API ثبت می‌شوند.

**دستیار — بررسی:** Build کل Solution موفق شد (`0` warning و `0` error). EF startup API را به‌عنوان design-time استفاده می‌کند و Migrationها با مدل جاری همگام هستند.
