### عنوان: [نوع: ماژول] انتقال `Cart` به Sliceهای مستقل و حفظ Snapshot محصول

**Labels:** `refactor`, `module:cart`, `vsa`, `production-safe`  
**Milestone:** `فاز ۴: عملیات خرید`

#### شرح و زمینه فنی

`Cart` باید از Contract محدود `IProductSnapshotReader` استفاده کند و هرگز Product Entity را Track یا Include نکند. عملیات Get Cart، Add Item، Set Quantity و Remove Item در Sliceهای جداگانه قرار می‌گیرند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Cart/Cart/Features/Cart/**`
- `Services/Cart/Cart/Features/Cart/CartEndpointSupport.cs`
- `Services/Cart/Cart/Domain/Carts/**`
- `Services/Cart/Cart/Persistence/CartDbContext.cs`
- `Shared/Shared/Contracts/CatalogProductSnapshot.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جداول `Carts` و `CartLines` بدون تغییر باقی می‌مانند.
- `CartLine.ProductId` فقط ID باقی می‌ماند.
- Snapshotهای نام، قیمت و سیاست تخفیف موجود در Cart حفظ می‌شوند.
- هیچ Foreign Key یا Constraint تغییر نمی‌کند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Get Cart به Slice مستقل.
- [ ] مرحله ۲: انتقال Add، Set Quantity و Remove به Sliceهای جداگانه.
- [ ] مرحله ۳: تزریق مستقیم `CartDbContext`.
- [ ] مرحله ۴: محدودسازی `IProductSnapshotReader` به خروجی Snapshot.
- [ ] مرحله ۵: حذف Helperهای عمومی غیرضروری.
- [ ] مرحله ۶: حفظ رفتار Cookie و Cart ID فعلی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Cart/Features/Cart/AddCartItem/
├── AddCartItemEndpoint.cs
├── AddCartItemRequest.cs
├── AddCartItemHandler.cs
└── AddCartItemValidator.cs
```

#### معیارهای پذیرش

- [ ] Cart هیچ Product Entity را Query نمی‌کند.
- [ ] ارتباط Cart با Catalog فقط از طریق Snapshot Contract است.
- [ ] عملیات Cart مستقیماً Context اختصاصی را مصرف می‌کنند.
- [ ] رفتار API و Cookie فعلی حفظ شده است.

---
