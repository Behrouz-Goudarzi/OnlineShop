### عنوان: [نوع: ماژول] انتقال `Catalog` به Vertical Slice Architecture

**Labels:** `refactor`, `module:catalog`, `vsa`, `production-safe`  
**Milestone:** `فاز ۲: انتقال ماژول‌های پایه`

#### شرح و زمینه فنی

Featureهای Product، Category، Image، Bundle، Related Product، Price و Discount باید به Sliceهای مستقل منتقل شوند. `CatalogDbContext` تنها مالک جداول Catalog باقی می‌ماند.

`Include()`های مربوط به `Images`، `BundleItems`، `RelatedProducts`، `PriceHistory` و `DiscountPolicies` فقط در همین Context مجاز هستند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Catalog/Catalog/Features/Products/**`
- `Services/Catalog/Catalog/Features/Categories/**`
- `Services/Catalog/Catalog/Registration.cs`
- `Services/Catalog/Catalog/Persistence/CatalogDbContext.cs`
- `Services/Catalog/Catalog/Persistence/Configurations/**`
- `Services/Catalog/Catalog/Domain/**`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- تمام Mappingهای `ToTable(...)` بدون تغییر حفظ می‌شوند.
- روابط داخلی Product با Child Entityها حفظ می‌شوند.
- `ProductId` در سایر ماژول‌ها فقط ID باقی می‌ماند.
- هیچ Join یا Include به Entityهای ماژول دیگر اضافه نمی‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Queryهای Product به Sliceهای `GetProducts` و `GetProduct`.
- [ ] مرحله ۲: انتقال Commandهای Product به Sliceهای مجزا.
- [ ] مرحله ۳: انتقال Categoryها به Sliceهای مستقل.
- [ ] مرحله ۴: انتقال Image، Bundle، Related Product و Discount.
- [ ] مرحله ۵: تزریق مستقیم `CatalogDbContext`.
- [ ] مرحله ۶: حفظ `IProductSnapshotReader` فقط به‌عنوان Contract بین‌ماژولی.
- [ ] مرحله ۷: حذف Registrationهای Featureمحور قدیمی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Catalog/Features/Products/
├── GetProducts/
│   ├── GetProductsEndpoint.cs
│   ├── GetProductsResponse.cs
│   └── GetProductsHandler.cs
├── GetProduct/
│   ├── GetProductEndpoint.cs
│   ├── GetProductResponse.cs
│   └── GetProductHandler.cs
├── CreateProduct/
│   ├── CreateProductEndpoint.cs
│   ├── CreateProductRequest.cs
│   ├── CreateProductHandler.cs
│   └── CreateProductValidator.cs
└── ArchiveProduct/
    ├── ArchiveProductEndpoint.cs
    └── ArchiveProductHandler.cs
```

#### معیارهای پذیرش

- [ ] هر عملیات Catalog در Slice مستقل قرار دارد.
- [ ] تمام Queryها مستقیماً از `CatalogDbContext` استفاده می‌کنند.
- [ ] `IProductSnapshotReader` تنها Contract بین‌ماژولی Catalog است.
- [ ] هیچ Repository یا Mediator اضافه نشده است.

---
