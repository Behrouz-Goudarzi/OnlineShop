### عنوان: [نوع: زیرساخت] بازطراحی Composition Root و ثبت Contextهای مستقل روی دیتابیس مشترک

**Labels:** `refactor`, `module:infrastructure`, `vsa`, `production-safe`  
**Milestone:** `فاز ۶: Composition Root`

#### شرح و زمینه فنی

همه ماژول‌ها باید به یک Connection String مربوط به دیتابیس زنده متصل شوند، اما هر ماژول Context اختصاصی خود را داشته باشد. هر Context فقط Entityهای مالک همان ماژول را Register می‌کند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Presentations/Api/Registration.cs`
- `Presentations/Api/Program.cs`
- `Presentations/Api/appsettings*.json`
- تمام `Services/*/*/Registration.cs`
- تمام `Services/*/*/Persistence/*DbContext.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- تمام Contextها به همان دیتابیس عملیاتی متصل می‌شوند.
- هیچ Contextی Entity متعلق به ماژول دیگر را Register نمی‌کند.
- تمام Mappingها با `.ToTable("ExistingTableName", "ExistingSchema")` حفظ می‌شوند.
- هیچ Migration خودکاری هنگام Startup اجرا نمی‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: تعریف Connection String مشترک و شفاف برای دیتابیس عملیاتی.
- [ ] مرحله ۲: ثبت هر Context با همان Connection String.
- [ ] مرحله ۳: حذف نام‌گذاری گمراه‌کننده Connection Stringها در صورت اشاره به یک DB واحد.
- [ ] مرحله ۴: بررسی `OnModelCreating` هر Context.
- [ ] مرحله ۵: جلوگیری از ثبت Entityهای غیرمالک در Model هر Context.
- [ ] مرحله ۶: انتقال Endpoint Registration به Composition Root ماژولار.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/
├── Catalog/ModuleRegistration.cs
├── Orders/ModuleRegistration.cs
├── Cart/ModuleRegistration.cs
└── Shared/DatabaseConnectionOptions.cs
```

#### معیارهای پذیرش

- [ ] همه Contextها به همان دیتابیس عملیاتی متصل هستند.
- [ ] هر Context فقط Model مالک خود را دارد.
- [ ] نام Table و Schema دقیقاً با دیتابیس فعلی یکسان است.
- [ ] هیچ Cross-context EF Query وجود ندارد.

---
