### عنوان: [نوع: زیرساخت] تهیه نقشه رسمی ماژول‌ها، مالکیت داده و وابستگی‌های بین‌ماژولی

**Labels:** `refactor`, `module:architecture`, `vsa`, `production-safe`  
**Milestone:** `فاز ۱: تثبیت معماری`

#### شرح و زمینه فنی

مالکیت هر جدول، Entity، Endpoint و Contract باید مشخص شود. هر جدول فقط یک Owner Module خواهد داشت و سایر ماژول‌ها فقط از طریق Primitive ID، Snapshot یا سرویس strongly typed با آن ارتباط می‌گیرند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Presentations/Api/Registration.cs`
- `Services/*/*/Persistence/*DbContext.cs`
- `Services/*/*/Domain/**/*.cs`
- `Shared/Shared/Contracts/*`
- `docs/tech/architecture/module-boundaries.md` (جدید)

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- هیچ Table، Column، Data Type، Schema، Foreign Key یا Constraint فیزیکی تغییر نمی‌کند.
- روابط فیزیکی بین ماژول‌ها حفظ می‌شوند، اما Navigation Property بین ماژول‌ها در C# مجاز نیست.
- این تسک فقط مالکیت منطقی داده و مرزهای Application را مستندسازی می‌کند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: استخراج فهرست جداول از Mappingها و Migrationهای موجود.
- [ ] مرحله ۲: تعیین Owner Module برای هر جدول.
- [ ] مرحله ۳: ثبت تمام وابستگی‌های `Catalog`، `Orders`، `Cart`، `Inventory`، `Payments` و `Identity`.
- [ ] مرحله ۴: تعریف ارتباطات مجاز و ممنوع بین ماژول‌ها.
- [ ] مرحله ۵: افزودن بررسی معماری برای جلوگیری از Reference غیرمجاز پروژه‌ها.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
docs/tech/architecture/
├── module-boundaries.md
├── data-ownership.md
└── cross-module-contracts.md
```

#### معیارهای پذیرش

- [ ] تمام جداول دارای Owner Module مشخص هستند.
- [ ] تمام ارتباطات بین‌ماژولی مستند شده‌اند.
- [ ] هیچ Dependency مبهم بین ماژول‌ها باقی نمانده است.
- [ ] هیچ تغییر Schema در Pull Request ایجاد نشده است.

---
