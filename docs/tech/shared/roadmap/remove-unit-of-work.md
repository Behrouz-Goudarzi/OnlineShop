### عنوان: [نوع: زیرساخت] حذف `IUnitOfWork`، Context abstraction و Repositoryهای عمومی

**Labels:** `refactor`, `module:shared`, `vsa`, `production-safe`  
**Milestone:** `فاز ۱: تثبیت معماری`

#### شرح و زمینه فنی

لایه `Shared/Shared/Seedwork/Database` باید از abstractionهای عمومی پاک‌سازی شود. `IUnitOfWork`، `IReadDbContext`، `IWriteDbContext` و `EfDbContext.Query<TEntity>()` باعث می‌شوند Handlerها به قراردادهای غیرتخصصی وابسته شوند.

هر Slice باید مستقیماً `DbContext` اختصاصی ماژول خود را دریافت کند و از `DbSet`های همان Context استفاده نماید.

#### فایل‌ها و کامپوننت‌های درگیر

- `Shared/Shared/Seedwork/Database/IUnitOfWork.cs`
- `Shared/Shared/Seedwork/Database/IReadDbContext.cs`
- `Shared/Shared/Seedwork/Database/IWriteDbContext.cs`
- `Shared/Shared/Seedwork/Database/EfDbContext.cs`
- `Shared/Shared/Seedwork/Database/Registration.cs`
- تمام `Persistence/I*DbContext.cs`
- تمام Handlerها و Endpointهای مصرف‌کننده این Interfaceها

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- این تغییر فقط در لایه Application و Persistence انجام می‌شود.
- هیچ Table Mapping یا Schema فیزیکی تغییر نمی‌کند.
- `SaveChangesAsync()` مستقیماً روی Context اختصاصی همان ماژول اجرا می‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ثبت مستقیم هر `DbContext` در DI.
- [ ] مرحله ۲: انتقال مصرف‌کنندگان از `I*DbContext` به Context مشخص.
- [ ] مرحله ۳: حذف `IUnitOfWork` از Registration.
- [ ] مرحله ۴: حذف `IReadDbContext` و `IWriteDbContext`.
- [ ] مرحله ۵: حذف `Query<TEntity>()` عمومی.
- [ ] مرحله ۶: حذف کامل Generic Repositoryهای احتمالی و واسطه‌های Legacy.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Catalog/
├── CatalogDbContext.cs
└── Features/
    └── Products/
        ├── GetProductsEndpoint.cs
        └── GetProductsHandler.cs
```

#### معیارهای پذیرش

- [ ] هیچ `IUnitOfWork` در کد Production وجود ندارد.
- [ ] هیچ Generic Repository یا Generic DbContext abstraction وجود ندارد.
- [ ] Handlerها مستقیماً Context اختصاصی ماژول را دریافت می‌کنند.
- [ ] هیچ Mediator یا In-Memory Mediator اضافه نشده است.

---
