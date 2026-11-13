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

### عنوان: [نوع: ماژول] انتقال `Identity` به ماژول مستقل با حفظ Mapping موجود

**Labels:** `refactor`, `module:identity`, `vsa`, `production-safe`  
**Milestone:** `فاز ۲: انتقال ماژول‌های پایه`

#### شرح و زمینه فنی

`Identity` باید مالک کامل کاربران، نقش‌ها و Refresh Tokenها باشد. `AuthEndpoints.cs` به Sliceهای مستقل برای Register، Login، Refresh Token، OTP و Change Password تقسیم می‌شود.

Navigation Property `RefreshToken.User` داخلی همین ماژول است و می‌تواند باقی بماند؛ اما هیچ ماژول تجاری نباید به `ApplicationUser` یا `IdentityDbContext` Reference مستقیم داشته باشد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Identity/Identity/Features/Auth/AuthEndpoints.cs`
- `Services/Identity/Identity/Persistence/IdentityDbContext.cs`
- `Services/Identity/Identity/Domain/*`
- `Services/Identity/Identity/IdentityRegistration.cs`
- `Presentations/Api/Registration.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- Mapping جداول Identity با نام‌ها و ستون‌های فعلی حفظ می‌شود.
- روابط داخلی `RefreshToken` و `ApplicationUser` بدون تغییر رفتاری باقی می‌مانند.
- هیچ جدول یا Constraint هویتی تغییر نمی‌کند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد Sliceهای `Register`، `Login`، `RefreshToken`، `VerifyOtp` و `ChangePassword`.
- [ ] مرحله ۲: تزریق مستقیم `IdentityDbContext` یا `UserManager` در هر Slice.
- [ ] مرحله ۳: انتقال DTO و Validator کنار همان Feature.
- [ ] مرحله ۴: حذف `AuthEndpoints.cs` تجمیعی.
- [ ] مرحله ۵: محدودسازی دسترسی سایر ماژول‌ها به Claims و Contractهای هویتی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Identity/Features/Auth/
├── Register/
│   ├── RegisterEndpoint.cs
│   ├── RegisterRequest.cs
│   ├── RegisterHandler.cs
│   └── RegisterValidator.cs
├── Login/
│   ├── LoginEndpoint.cs
│   ├── LoginRequest.cs
│   ├── LoginHandler.cs
│   └── LoginValidator.cs
└── RefreshToken/
    ├── RefreshTokenEndpoint.cs
    ├── RefreshTokenRequest.cs
    └── RefreshTokenHandler.cs
```

#### معیارهای پذیرش

- [ ] تمام Endpointهای Identity به Slice مستقل منتقل شده‌اند.
- [ ] هیچ ماژول تجاری به `ApplicationUser` وابسته نیست.
- [ ] Contractهای Login، Refresh و OTP حفظ شده‌اند.
- [ ] هیچ Navigation Property بین Identity و ماژول‌های تجاری ایجاد نشده است.

---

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

### عنوان: [نوع: ماژول] انتقال `Content`، `Advertising` و `Engagement` با قطع وابستگی مدل‌ها

**Labels:** `refactor`, `module:content-advertising-engagement`, `vsa`, `production-safe`  
**Milestone:** `فاز ۳: انتقال ماژول‌های تجاری`

#### شرح و زمینه فنی

`ContentPage.ProductId`، `Campaign.ProductId`، `Campaign.ContentPageId`، `CustomerId` و `CatalogProductId` فقط ID باقی می‌مانند. این ماژول‌ها نباید `CatalogDbContext` یا `IdentityDbContext` را Query کنند.

Endpointهای تجمیعی `Content`، `Advertising`، `Favorites` و `Comments` به Sliceهای کوچک و مستقل منتقل می‌شوند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Content/Content/Features/**`
- `Services/Content/Content/Domain/ContentPage.cs`
- `Services/Content/Content/Persistence/ContentDbContext.cs`
- `Services/Advertising/Advertising/Features/AdvertisingEndpoints.cs`
- `Services/Advertising/Advertising/Domain/Campaign.cs`
- `Services/Engagement/Engagement/Features/Favorites/FavoriteEndpoints.cs`
- `Services/Engagement/Engagement/Features/Comments/CommentEndpoints.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- ستون‌های `ProductId` و `ContentPageId` تغییر نمی‌کنند.
- Foreign Keyهای فیزیکی حذف نمی‌شوند.
- هیچ Navigation Property بین Content، Advertising، Engagement و Catalog ایجاد نمی‌شود.
- جداول و Schemaهای فعلی با `.ToTable(...)` حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد Sliceهای Page شامل Create، Update، Publish، Archive و Get.
- [ ] مرحله ۲: ایجاد Sliceهای Campaign شامل Create، Activate، Pause و Archive.
- [ ] مرحله ۳: ایجاد Sliceهای Favorite شامل List، Add و Remove.
- [ ] مرحله ۴: ایجاد Sliceهای Comment شامل List، Add و Moderate.
- [ ] مرحله ۵: تزریق مستقیم Context اختصاصی هر ماژول.
- [ ] مرحله ۶: حذف Cross-context Query و جایگزینی آن با Contract در صورت نیاز.
- [ ] مرحله ۷: حذف فایل‌های Endpoint تجمیعی.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Advertising/Features/Campaigns/ActivateCampaign/
├── ActivateCampaignEndpoint.cs
├── ActivateCampaignHandler.cs
└── ActivateCampaignResponse.cs
```

#### معیارهای پذیرش

- [ ] این ماژول‌ها به `ApplicationUser` یا Product Entity وابسته نیستند.
- [ ] تمام عملیات در Slice مستقل قرار دارند.
- [ ] شناسه‌های بین‌ماژولی Primitive یا Strongly Typed باقی مانده‌اند.
- [ ] هیچ Cross-context Include یا Join وجود ندارد.

---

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

### عنوان: [نوع: ماژول] انتقال `Shipping`، `Payments` و `Accounting` با حفظ شناسه‌های Cross-Module

**Labels:** `refactor`, `module:shipping-payments-accounting`, `vsa`, `production-safe`  
**Milestone:** `فاز ۴: عملیات خرید`

#### شرح و زمینه فنی

فایل `ShippingEndpoints.cs` به Sliceهای Methods، Zones، Slots و Quote تقسیم شود. `PaymentChannel.AccountingAccountId` فقط ID باقی بماند و Payments هرگز `AccountingDbContext` را دریافت نکند.

برای ارتباط بین Orders و Shipping، سرویس strongly typed مانند `IShippingQuoteService` تعریف شود. اعتبارسنجی حسابداری و Payment نیز از طریق Contract انجام شود، نه EF Join.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Shipping/Shipping/Features/ShippingEndpoints.cs`
- `Services/Shipping/Shipping/Features/ShippingContracts.cs`
- `Services/Shipping/Shipping/Persistence/ShippingDbContext.cs`
- `Services/Payments/Payments/Features/Channels/**`
- `Services/Payments/Payments/Domain/Channels/PaymentChannel.cs`
- `Services/Accounting/Accounting/Features/**`
- `Services/Orders/Orders/Domain/Orders/Order.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جدول‌ها و ستون‌های Shipping، Payments و Accounting بدون تغییر باقی می‌مانند.
- `ShippingMethodId`، `ShippingZoneId` و `AccountingAccountId` فقط ID هستند.
- هیچ Navigation Property بین این ماژول‌ها اضافه نمی‌شود.
- Foreign Keyهای فیزیکی موجود حذف یا اصلاح نمی‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد Sliceهای مدیریت Method، Zone و Slot.
- [ ] مرحله ۲: ایجاد Slice عمومی `GetShippingQuote`.
- [ ] مرحله ۳: تعریف و ثبت `IShippingQuoteService`.
- [ ] مرحله ۴: انتقال Payment Channel به Sliceهای مستقل.
- [ ] مرحله ۵: انتقال Account و Journal Entry به Sliceهای مستقل.
- [ ] مرحله ۶: جایگزینی دسترسی مستقیم Cross-context با Contract.
- [ ] مرحله ۷: تزریق مستقیم Context اختصاصی در Handlerها.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Shipping/Features/Quotes/GetShippingQuote/
├── GetShippingQuoteEndpoint.cs
├── GetShippingQuoteRequest.cs
├── GetShippingQuoteResponse.cs
├── GetShippingQuoteHandler.cs
└── GetShippingQuoteValidator.cs
```

#### معیارهای پذیرش

- [ ] Orders هیچ `ShippingDbContext`ای دریافت نمی‌کند.
- [ ] Payments به Accounting Entity دسترسی مستقیم ندارد.
- [ ] ارتباطات فقط از طریق Contractهای strongly typed انجام می‌شوند.
- [ ] هیچ Cross-context Include یا Join وجود ندارد.

---

### عنوان: [نوع: ماژول] بازطراحی `Orders` به‌عنوان Orchestrator بدون EF Cross-Context

**Labels:** `refactor`, `module:orders`, `vsa`, `production-safe`  
**Milestone:** `فاز ۵: Orchestration سفارش`

#### شرح و زمینه فنی

`Orders` نقطه اتصال Catalog، Identity، Shipping و Payments است. این اتصال باید با Contractهای strongly typed انجام شود. Handler ایجاد سفارش از Product Snapshot، Shipping Quote و اعتبارسنجی Payment استفاده می‌کند و هیچ Entity خارجی را Track نمی‌نماید.

اطلاعات `CustomerName`، `ProductName`، `UnitPrice` و Discount به‌عنوان Snapshot سفارش حفظ می‌شوند تا تغییرات بعدی ماژول‌های دیگر تاریخچه سفارش را تغییر ندهد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/Orders/Orders/Features/Orders/**`
- `Services/Orders/Orders/Domain/Orders/**`
- `Services/Orders/Orders/Persistence/OrdersDbContext.cs`
- `Services/Orders/Orders/Persistence/Configurations/OrdersConfiguration.cs`
- `Shared/Shared/Contracts/CatalogProductSnapshot.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- جداول `Orders` و `OrderLines` بدون تغییر باقی می‌مانند.
- `CustomerId`، `ProductId`، `PaymentChannelId` و شناسه‌های Shipping فقط ID هستند.
- هیچ Navigation Property به Identity، Catalog، Payments یا Shipping اضافه نمی‌شود.
- Snapshotهای موجود سفارش حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: انتقال Get Orders به Slice مستقل.
- [ ] مرحله ۲: انتقال Create Order به Handler مستقل.
- [ ] مرحله ۳: انتقال Change Order Status به Slice مستقل.
- [ ] مرحله ۴: تعریف Contractهای Product، Shipping و Payment.
- [ ] مرحله ۵: حذف کامل Cross-context Query.
- [ ] مرحله ۶: تعریف سیاست Idempotency برای ایجاد سفارش.
- [ ] مرحله ۷: حفظ تراکنش فقط در محدوده `OrdersDbContext`.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/Orders/Features/Orders/CreateOrder/
├── CreateOrderEndpoint.cs
├── CreateOrderRequest.cs
├── CreateOrderResponse.cs
├── CreateOrderHandler.cs
└── CreateOrderValidator.cs
```

#### معیارهای پذیرش

- [ ] ایجاد سفارش فقط Contractهای strongly typed را مصرف می‌کند.
- [ ] هیچ `Include()` یا Join بین Contextها وجود ندارد.
- [ ] Snapshot اطلاعات محصول و مشتری در سفارش حفظ می‌شود.
- [ ] تغییر وضعیت سفارش مستقل و قابل مدیریت است.
- [ ] درخواست تکراری باعث ایجاد سفارش تکراری نمی‌شود.

---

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

### عنوان: [نوع: زیرساخت] انتقال کامل Endpointها به ساختار Feature Collocation

**Labels:** `refactor`, `module:all`, `vsa`, `production-safe`  
**Milestone:** `فاز ۶: Composition Root`

#### شرح و زمینه فنی

تمام DTOها، Handlerها، Validatorها و Endpointهای هر عملیات باید در یک پوشه Feature قرار گیرند. فایل‌های تجمیعی مانند `ShippingEndpoints.cs`، `AdvertisingEndpoints.cs` و `AuthEndpoints.cs` حذف یا به Sliceهای کوچک تقسیم می‌شوند.

Minimal API Endpoint فقط مسئول Binding، Authorization و فراخوانی Handler همان Slice خواهد بود.

#### فایل‌ها و کامپوننت‌های درگیر

- `Services/*/*/Features/**/*Endpoints.cs`
- `Services/*/*/Features/**/*Contracts.cs`
- `Services/*/*/Registration.cs`
- `Shared/Shared/Seedwork/Web/ValidationEndpointFilter.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- این تغییر فقط سازمان‌دهی کد و مسیر اجرای Application است.
- هیچ Mapping، جدول یا Constraint تغییر نمی‌کند.
- Routeهای عمومی در صورت نیاز با Compatibility حفظ می‌شوند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: ایجاد ساختار `Features/[FeatureName]/`.
- [ ] مرحله ۲: انتقال Request و Response به Slice مربوط.
- [ ] مرحله ۳: انتقال Validator به همان Slice.
- [ ] مرحله ۴: انتقال منطق EF به Handler همان Feature.
- [ ] مرحله ۵: حفظ Authorization Policyهای فعلی.
- [ ] مرحله ۶: حذف فایل‌های Endpoint تجمیعی.
- [ ] مرحله ۷: جلوگیری از ایجاد فایل‌های Feature چندمنظوره جدید.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Modules/[ModuleName]/Features/[FeatureName]/
├── [Feature]Endpoint.cs
├── [Feature]Request.cs
├── [Feature]Response.cs
├── [Feature]Handler.cs
└── [Feature]Validator.cs
```

#### معیارهای پذیرش

- [ ] هر Feature تمام اجزای خود را در یک پوشه دارد.
- [ ] هیچ فایل Endpoint چندمنظوره بزرگ باقی نمانده است.
- [ ] Endpointها به Mediator یا Service Locator وابسته نیستند.
- [ ] هر Handler فقط Context و Contractهای مورد نیاز خود را دریافت می‌کند.

---

### عنوان: [نوع: زیرساخت] تعریف Contractهای strongly typed برای ارتباط بین ماژول‌ها

**Labels:** `refactor`, `module:contracts`, `vsa`, `production-safe`  
**Milestone:** `فاز ۶: Composition Root`

#### شرح و زمینه فنی

ارتباط بین ماژول‌ها باید با Contract محدود و هدفمند انجام شود. Contract نباید Entity یا `DbContext` برگرداند و باید فقط Snapshot، Result یا عملیات مورد نیاز را ارائه کند.

Contractهای پیشنهادی شامل `IProductSnapshotReader`، `IShippingQuoteService`، `IPaymentChannelValidator` و `IAccountingAccountLookup` هستند.

#### فایل‌ها و کامپوننت‌های درگیر

- `Shared/Shared/Contracts/CatalogProductSnapshot.cs`
- `Services/Cart/Cart/Registration.cs`
- `Services/Orders/Orders/Registration.cs`
- `Services/Shipping/Shipping/Registration.cs`
- `Services/Payments/Payments/Registration.cs`
- `Services/Accounting/Accounting/Registration.cs`

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- Contractها هیچ تغییری در Schema ایجاد نمی‌کنند.
- پیاده‌ساز هر Contract فقط Context ماژول مالک خود را مصرف می‌کند.
- Entityهای EF از مرز ماژول عبور نمی‌کنند.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: محدودکردن `IProductSnapshotReader` به Snapshot.
- [ ] مرحله ۲: تعریف Contract برای Shipping Quote.
- [ ] مرحله ۳: تعریف Contract برای Payment و Accounting.
- [ ] مرحله ۴: ثبت پیاده‌سازها در DI.
- [ ] مرحله ۵: حذف Reference مستقیم به پروژه مالک داده از Handlerها.
- [ ] مرحله ۶: جلوگیری از عبور Entity و `DbContext` از Contractها.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Shared/Contracts/
├── CatalogProductSnapshot.cs
├── ShippingQuote.cs
├── PaymentChannelReference.cs
└── AccountingAccountReference.cs
```

#### معیارهای پذیرش

- [ ] هیچ Contractای Entity یا `DbContext` برنمی‌گرداند.
- [ ] ارتباط بین ماژول‌ها با Interfaceهای strongly typed انجام می‌شود.
- [ ] Cross-module `Include()` و EF Join وجود ندارد.
- [ ] Dependency Graph ماژول‌ها یک‌طرفه و قابل کنترل است.

---

### عنوان: [نوع: زیرساخت] انتشار تدریجی ماژول‌ها با Feature Flag و Rollback بدون تغییر دیتابیس

**Labels:** `refactor`, `module:platform`, `vsa`, `production-safe`  
**Milestone:** `فاز ۷: انتشار تدریجی`

#### شرح و زمینه فنی

مهاجرت باید تدریجی انجام شود. هر Slice جدید پشت Feature Flag یا Compatibility Route قرار گیرد و پس از پایش رفتار عملیاتی، مسیر Legacy حذف شود. Rollback باید فقط با تغییر Routing یا Flag انجام شود و به تغییر دیتابیس نیاز نداشته باشد.

#### فایل‌ها و کامپوننت‌های درگیر

- `Presentations/Api/Registration.cs`
- `Presentations/Api/Program.cs`
- `Presentations/Api/appsettings*.json`
- `src/Infrastructure/FeatureFlags/*` (جدید)
- تمام Featureهای مهاجرت‌یافته

#### تضمین ایمنی دیتابیس عملیاتی (Production Safety)

- هیچ Dual Write کنترل‌نشده‌ای روی جداول انجام نمی‌شود.
- مسیر Legacy و مسیر جدید از Schema موجود استفاده می‌کنند.
- Rollback بدون تغییر Table، Column یا Constraint انجام می‌شود.

#### مراحل پیاده‌سازی فنی

- [ ] مرحله ۱: تعریف Feature Flag برای هر Slice مهاجرت‌یافته.
- [ ] مرحله ۲: فعال‌سازی تدریجی مسیرهای Read.
- [ ] مرحله ۳: فعال‌سازی تدریجی عملیات Write پس از تأیید رفتار.
- [ ] مرحله ۴: پایش خطا، Latency و مصرف Database.
- [ ] مرحله ۵: حذف مسیر Legacy پس از دوره پایش.
- [ ] مرحله ۶: مستندسازی فرآیند Rollback.

#### ساختار قرارگیری فایل‌ها در اسلایس (Target Layout)

```text
src/Infrastructure/Release/
├── FeatureFlagOptions.cs
├── ModuleRolloutPolicy.cs
└── CompatibilityRouting.cs
```

#### معیارهای پذیرش

- [ ] هر Slice قابلیت فعال و غیرفعال‌شدن مستقل دارد.
- [ ] Rollback بدون تغییر Schema ممکن است.
- [ ] حذف Legacy فقط پس از تأیید معیارهای عملیاتی انجام می‌شود.
- [ ] انتشار جدید باعث Downtime یا قفل Schema نمی‌شود.

---

## ترتیب اجرای پیشنهادی

۱. تهیه نقشه مالکیت داده و مرز ماژول‌ها  
۲. توقف Migration خودکار در Startup  
۳. حذف `IUnitOfWork` و Context abstractionهای عمومی  
۴. انتقال `Identity` و `Catalog`  
۵. انتقال `Inventory`، `Content`، `Advertising` و `Engagement`  
۶. انتقال `Cart` و تثبیت Snapshot Contract  
۷. انتقال `Shipping`، `Payments` و `Accounting`  
۸. بازطراحی `Orders` و Orchestration بین‌ماژولی  
۹. بازسازی Composition Root و Connection String مشترک  
۱۰. انتقال کامل Endpointها به Feature Collocation  
۱۱. انتشار تدریجی با Feature Flag و Rollback بدون تغییر دیتابیس
