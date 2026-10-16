# پایهٔ سرویس Inventory

## کاربر
برای فروشگاه حضوری با انبار فروشگاه، انبار منزل، خرید از بنکداران و تولیدکنندگان آینده، پروژهٔ Inventory در Services ایجاد شود.

## دستیار
پروژهٔ مستقل `Services/Inventory/Inventory` با bounded context جدا از Catalog ایجاد شد. Domain شامل StockLocation، Supplier، PurchaseReceipt، PurchaseReceiptLine و immutable StockLedgerEntry است. مکان‌های فروشگاه/منزل/انبار، نوع تأمین‌کننده بنکدار/تولیدکننده/توزیع‌کننده، فاکتور خرید و مبنای موجودی ورود/خروج مدل شدند. ارتباط با کالا فقط توسط `CatalogProductId` محلی است و reference مستقیم به پروژهٔ Catalog وجود ندارد.

## کاربر
Featureهای انبارداری ایجاد و در BackOffice اضافه شوند.

## دستیار
Featureهای location، supplier، purchase receipt، receive و read modelهای balance/ledger افزوده شدند. `InitialInventory` migration اعمال شد، API به Inventory وصل شد و صفحهٔ `/inventory` BackOffice با client واقعی برای ثبت محل، تأمین‌کننده و رسید خرید/ورود کالا و نمایش موجودی/ledger جایگزین شد.

## کاربر
برای entityها DbSet ایجاد شود (Catalog و Inventory).

## دستیار
DbSet برای entityهای دارای identity اضافه شد: Catalog (ProductImage، BundleItem، ProductPriceHistory، DiscountPolicy، RelatedProduct) و Inventory (PurchaseReceiptLine). owned value objectها به‌دلیل محدودیت EF DbSet نگرفتند. Build Release و ۵۸ تست موفق بودند و has-pending-model-changes برای هر دو context بدون تغییر بود.
