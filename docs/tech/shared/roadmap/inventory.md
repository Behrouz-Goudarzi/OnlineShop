### عنوان: [نوع: ماژول] انتقال `Inventory` با حفظ مالکیت Stock Ledger و Purchase Receipt

**Labels:** `refactor`, `module:inventory`, `vsa`, `production-safe`  
**Milestone:** `فاز ۳: انتقال ماژول‌های تجاری`

#### شرح و زمینه فنی

Featureهای Suppliers، Stock، Locations و Purchase Receipt به Sliceهای مستقل منتقل شوند. `CatalogProductId` بین Inventory و Catalog فقط ID خواهد بود و به Navigation Property تبدیل نمی‌شود.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Inventory/Inventory/Features/**`
- `Services/Inventory/Inventory/Persistence/InventoryDbContext.cs`
- `Services/Inventory/Inventory/Persistence/Configurations/InventoryConfiguration.cs`
- `Services/Inventory/Inventory/Domain/**`
- `Services/Inventory/Inventory/Registration.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جداول Stock، Ledger، Supplier و Purchase Receipt بدون تغییر باقی می‌مانند.
- روابط داخلی Receipt و Lines حفظ می‌شوند.
- `ProductId` فقط ID است و Navigation Property به Catalog ندارد.
- Migrationهای موجود بدون بازتولید مخرب حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Queryهای Supplier و Location.
- [ ] مرحله ۲: انتقال عملیات ثبت و اصلاح Stock Ledger.
- [ ] مرحله ۳: انتقال عملیات Purchase Receipt.
- [ ] مرحله ۴: تزریق مستقیم `InventoryDbContext`.
- [ ] مرحله ۵: تعریف Contract Snapshot محصول در صورت نیاز.
- [ ] مرحله ۶: حذف Endpointها و Handlerهای تجمیعی Legacy.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Inventory/Features/Purchasing/ReceivePurchaseReceipt/
├── ReceivePurchaseReceiptEndpoint.cs
├── ReceivePurchaseReceiptRequest.cs
├── ReceivePurchaseReceiptHandler.cs
└── ReceivePurchaseReceiptValidator.cs
```

#### معیارهای پذیرش

- [ ] Inventory هیچ Entityای از Catalog را Query نمی‌کند.
- [ ] عملیات Stock و Receipt با Context اختصاصی انجام می‌شوند.
- [ ] روابط داخلی Inventory بدون تغییر رفتاری کار می‌کنند.
- [ ] هیچ Cross-context Join یا Include وجود ندارد.

---
