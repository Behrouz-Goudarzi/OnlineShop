### عنوان: [نوع: زیرساخت] توقف اجرای خودکار Migration در زمان Startup

**Labels:** `refactor`, `module:infrastructure`, `vsa`, `production-safe`  
**Milestone:** `فاز ۱: تثبیت معماری`

#### شرح و زمینه فنی

در `Presentations/Api/Program.cs` همه `DbContext`ها شناسایی شده و با `Database.MigrateAsync()` به‌صورت خودکار تغییر داده می‌شوند. این رفتار باید از مسیر Production حذف شود؛ زیرا می‌تواند باعث قفل Schema، تغییر ناخواسته ساختار یا توقف سرویس شود.

Migrationهای موجود فقط تاریخچه Schema هستند. هر تغییر جدید باید به SQL قابل بازبینی تبدیل شده و خارج از فرآیند Startup، با تأیید DBA اجرا شود.

#### فایل‌ها و کامپوننت‌های درگیر

- `Presentations/Api/Program.cs`
- `Presentations/Api/Registration.cs`
- `Services/*/*/Persistence/Migrations/*`
- `Services/*/*/Persistence/*DbContextFactory.cs`
- `Presentations/Api/appsettings*.json`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- هیچ Migration مخربی تولید یا اجرا نمی‌شود.
- `Database.MigrateAsync()` از مسیر Startup Production حذف می‌شود.
- نام و ساختار جداول فعلی بدون تغییر باقی می‌ماند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: حذف Migration خودکار از مسیر Production.
- [ ] مرحله ۲: ایجاد فرآیند جداگانه برای تولید SQL Migration.
- [ ] مرحله ۳: بازبینی Migrationهای دارای Database یا Connection String مستقل.
- [ ] مرحله ۴: تعریف فرآیند تأیید DBA قبل از هر تغییر Schema.
- [ ] مرحله ۵: محدودکردن اجرای Migration توسعه به محیط Development.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Infrastructure/Database/
├── DatabaseStartupGuard.cs
├── MigrationScriptGenerator.cs
└── ProductionMigrationPolicy.cs
```

#### معیارهای پذیرش

- [ ] Startup Production هیچ Migrationای اجرا نمی‌کند.
- [ ] SQL تغییرات قابل تولید و بازبینی است.
- [ ] اجرای تغییرات Schema نیازمند تأیید صریح است.
- [ ] هیچ جدول یا Constraint عملیاتی تغییر نکرده است.

---
