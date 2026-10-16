# راهنمای Migration و Database در Catalog

تمام دستورات زیر را از ریشهٔ repository (`OnlineShop`) اجرا کنید. پروژهٔ startup،
API است تا connection string از `Presentations/Api/appsettings.json` خوانده شود.

## قرارداد ثابت پروژه

```powershell
$Project = "Services/Catalog/Catalog/Catalog.csproj"
$Startup = "Presentations/Api/Api.csproj"
$Context = "CatalogDbContext"
```

در PowerShell می‌توان متغیرها را یک‌بار تعریف کرد و در دستورات زیر استفاده کرد.

## مشاهدهٔ وضعیت

نمایش DbContext و provider:

```powershell
dotnet ef dbcontext info `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

نمایش migrationها:

```powershell
dotnet ef migrations list `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

بررسی همگام‌بودن مدل و migration:

```powershell
dotnet ef migrations has-pending-model-changes `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

## ایجاد Migration جدید

بعد از تغییر Entity، Value Object یا configuration:

```powershell
dotnet ef migrations add MigrationName `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext `
  --output-dir Persistence/Migrations
```

نام migration باید توصیفی باشد؛ برای نمونه:

```powershell
dotnet ef migrations add AddProductSearchFields `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext `
  --output-dir Persistence/Migrations
```

## حذف آخرین Migration

فقط آخرین migration را حذف می‌کند و زمانی استفاده شود که هنوز به دیتابیس اعمال
نشده یا حذف آن از دیتابیس مورد تأیید است:

```powershell
dotnet ef migrations remove `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

اگر migration قبلاً روی دیتابیس اعمال شده، ابتدا دیتابیس را به migration قبلی
برگردانید و سپس آن را حذف کنید:

```powershell
dotnet ef database update PreviousMigrationName `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

## ایجاد یا به‌روزرسانی دیتابیس

اعمال همهٔ migrationهای موجود و ایجاد دیتابیس در صورت نبودن:

```powershell
dotnet ef database update `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

در وضعیت فعلی، این دستور دیتابیس `OnlineShopCatalog` را روی
`(localdb)\MSSQLLocalDB` ایجاد و migrationهای `InitialCatalog` و
`AddCatalogCategories` را اعمال می‌کند.

اعمال تا یک migration مشخص:

```powershell
dotnet ef database update MigrationName `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

برگرداندن کامل دیتابیس به قبل از اولین migration:

```powershell
dotnet ef database update 0 `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext
```

این دستور destructive است و همهٔ جدول‌های ایجادشده توسط migrationها را حذف
می‌کند؛ برای محیط production از آن استفاده نکنید.

## تولید SQL برای بررسی یا استقرار

```powershell
dotnet ef migrations script `
  --project Services/Catalog/Catalog/Catalog.csproj `
  --startup-project Presentations/Api/Api.csproj `
  --context CatalogDbContext `
  --idempotent `
  --output Services/Catalog/Catalog/Persistence/Migrations/catalog.sql
```

فایل SQL تولیدشده را بدون بررسی و تأیید روی production اجرا نکنید.
