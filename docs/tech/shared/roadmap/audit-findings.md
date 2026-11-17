# نقشه راه مهاجرت به Modular Monolith با Vertical Slice Architecture

## یافته‌های ممیزی

- ماژول‌های فعلی در مسیر `Services/*` قرار دارند، اما بسیاری از Featureها هنوز در فایل‌های Endpoint تجمیعی پیاده‌سازی شده‌اند.
- ماژول‌های فعلی شامل `Catalog`، `Inventory`، `Accounting`، `Orders`، `Payments`، `Cart`، `Identity`، `Engagement`، `Content`، `Advertising`، `Shipping` و `SiteSettings` هستند.
- تمام ماژول‌ها `DbContext` جداگانه دارند، اما `IReadDbContext`، `IWriteDbContext`، `IUnitOfWork` و `EfDbContext.Query<TEntity>()` وابستگی عمومی ایجاد می‌کنند.
- `Presentations/Api/Program.cs` همه Migrationها را هنگام Startup اجرا می‌کند که برای دیتابیس عملیاتی ناامن است.
- در محیط توسعه، Connection Stringهای متعدد به دیتابیس مشترک `OnlineShopdb` اشاره می‌کنند؛ این توپولوژی باید در Production نیز به‌صورت شفاف و کنترل‌شده مدل شود.
- ارتباطات فعلی مانند `IProductSnapshotReader`، `ProductId`، `CustomerId` و `AccountingAccountId` مبنای مناسبی برای قطع وابستگی EF بین ماژول‌ها هستند.
- `Include()`های فعلی مانند `Catalog`، `Cart` و `Identity` فقط درون همان ماژول قابل قبول‌اند؛ Cross-context Join و Include نباید ایجاد شود.

---
