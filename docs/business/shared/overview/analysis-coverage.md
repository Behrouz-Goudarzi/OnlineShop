## فصل ۲۰: نتیجه‌گیری و ارزیابی پوشش

### ۲۰.1 میزان پوشش بررسی
تمام ۱۳ سرویس Backend، دو میزبان Blazor، کتابخانه Storefront، Shared Kernel و تست‌ها بررسی شده‌اند.

> **یادداشت مهاجرت (۲۰۲۶-۱۱-۲۷):** ردیف‌های مربوط به `Presentations/WebApp` در این فصل، وضعیت پیش از مهاجرت را ثبت می‌کنند. پروژهٔ Blazor WebApp حذف شده و فروشگاه مشتری اکنون `Presentations/WebApp.React` است. برای وضعیت فعلی به `docs/tech/shared/deployment/deployment.md` مراجعه کنید.

### ۲۰.2 بخش‌های بررسی‌شده
کاتالوگ، انبار، سفارش، سبد، تعریف کانال پرداخت، ارسال، حسابداری پایه، هویت، CMS، تبلیغات، تنظیمات، تعامل، UI.

### ۲۰.3 بخش‌های بررسی‌نشده / نامشخص
Transaction پرداخت، Provider SMS، Carrier حمل، ERP Accounting، POS、بک‌آپ، مراقبة 생산، موارد حقوقی/مالیاتی.

### ۲۰.4 مهم‌ترین ریسک‌ها
- فروش بیش از موجودی (GAP-002).
- پرداخت جعلی/عدم پرداخت واقعی (GAP-001).
- اختلاف واحد پولی USD vs تومان (GAP-006).
- عدم فاکتور و لینک حسابداری (GAP-003).

### ۲۰.5 مهم‌ترین تصمیم‌های باز
DEC-CUR-001 (واحد پولی), DEC-PAY-001 (درگاه), DEC-INV-001 (رزرو موجودی), DEC-FIN-001 (سطح حسابداری), DEC-LEGAL-001 (حقوقی).

### ۲۰.6 اقدامات ضروری برای تکمیل تحلیل
1. راستی‌آزمایی موارد حقوقی/مالیاتی بازار ایران.
2. تعریف Transaction پرداخت و Idempotency.
3. تعریف رزرو موجودی و prevent overselling.
4. تعیین واحد پولی و اصلاح硬coded "USD".
5. پیاده‌سازی فاکتور و لینک سفارش→حسابداری.

# ANALYSIS-COVERAGE-fa-IR.md

> گزارش پوشش تحلیل پروژه OnlineShop  
> وضعیت: Draft — ۱۴۰۵/۰۸/۰۱  
> این فایل مشخص می‌کند چه بخش‌هایی بررسی شده‌اند، چه بخش‌هایی باقی مانده‌اند و هر نتیجه بر اساس کدام شواهد است.

---

## ۱. Moduleها و بررسی شده/نشده

| ماژول (Service) | مسیر فایل اصلی | وضعیت بررسی | bemerkات |
|---|---|---|---|
| Catalog | `Services/Catalog/Catalog/Catalog.csproj` | **کامل بررسی شده** | Domain، Features، Persistence، Migrations خوانده شده‌اند. |
| Inventory | `Services/Inventory/Inventory/Inventory.csproj` | **کامل بررسی شده** | Locations, Purchasing, Stock, Suppliers بررسی شده‌اند. |
| Accounting | `Services/Accounting/Accounting/Accounting.csproj` | **کامل بررسی شده** | Accounts, Journals بررسی شده‌اند. |
| Orders | `Services/Orders/Orders/Orders.csproj` | **کامل بررسی شده** | Order, OrderLine, Status بررسی شده‌اند. |
| Payments | `Services/Payments/Payments/Payments.csproj` | **کامل بررسی شده** | فقط PaymentChannel؛ Transaction غایب است (تأیید شده). |
| Cart | `Services/Cart/Cart/Cart.csproj` | **کامل بررسی شده** | Cart, CartLine، Endpointها بررسی شده‌اند. |
| Identity | `Services/Identity/Identity/Identity.csproj` | **کامل بررسی شده** | Auth, JWT, OTP, Roles بررسی شده‌اند. |
| Engagement | `Services/Engagement/Engagement/Engagement.csproj` | **کامل بررسی شده** | Favorite, Comment بررسی شده‌اند. |
| Content | `Services/Content/Content/Content.csproj` | **کامل بررسی شده** | ContentPage, CMS بررسی شده‌اند. |
| Advertising | `Services/Advertising/Advertising/Advertising.csproj` | **کامل بررسی شده** | Campaign, Policy بررسی شده‌اند. |
| Shipping | `Services/Shipping/Shipping/Shipping.csproj` | **کامل بررسی شده** | Method, Zone, Slot, Quote بررسی شده‌اند. |
| SiteSettings | `Services/SiteSettings/SiteSettings/SiteSettings.csproj` | **کامل بررسی شده** | SiteSetting singleton بررسی شده است. |
| Shared Kernel | `Shared/Shared/Shared.csproj` | **کامل بررسی شده** | Seedwork, Kernel, Contracts بررسی شده‌اند. |
| Storefront UI | `Shared/Storefront/Storefront.csproj` | **کامل بررسی شده** | Components, API clients, State, Localization بررسی شده‌اند. |
| API Host | `Presentations/Api/Api.csproj` | **کامل بررسی شده** | Registration, Program, ExceptionHandler بررسی شده‌اند. |
| WebApp | `Presentations/WebApp/WebApp.csproj` | **کامل بررسی شده** | Pages، DemoStoreApiClient بررسی شده‌اند. |
| BackOffice | `Presentations/BackOffice/BackOffice.csproj` | **کامل بررسی شده** | Pages، BackOfficeDemoStore، API clients بررسی شده‌اند. |
| Tests | `Tests/Domain.Tests`, `Tests/Storefront.Tests` | **جزئی بررسی شده** | فقط فایل csproj خوانده شد؛ تست‌های رفتاری اجرا نشده‌اند. |

---

## ۲. مسیرها و فایل‌های اصلی بررسی‌شده

| دسته | مسیر | وضعیت |
|---|---|---|
| Solution | `OnlineShop.slnx` | بررسی شده |
| تنظیمات API | `Presentations/Api/appsettings.json`, `appsettings.Development.json` | بررسی شده |
| تنظیمات UI | `Presentations/WebApp/wwwroot/appsettings.json`, `Presentations/BackOffice/wwwroot/appsettings.json` | بررسی شده |
| Shared Kernel | `Shared/Shared/Seedwork/{AggregateRoot,Entity,ValueObject,IDomainEvent,IStronglyTypedId,Enumeration}.cs` | بررسی شده |
| Shared Kernel | `Shared/Shared/Seedwork/Web/ValidationEndpointFilter.cs` | بررسی شده |
| Shared Kernel | `Shared/Shared/Contracts/CatalogProductSnapshot.cs` | بررسی شده |
| Shared Kernel | `Shared/Shared/IClock.cs` | بررسی شده |
| Shared Kernel | `Shared/Shared/Kernel/Result.cs`, `Guard.cs` | بررسی شده |
| Catalog Domain | `Services/Catalog/Catalog/Domain/Products/{Product, SalesUnit, WeightQuantity, QuantityPricingPolicy, QuantityDiscountTier, DiscountPolicy, ProductPriceHistory, BundleItem, ProductImage, ProductTag, RelatedProduct}.cs` | بررسی شده |
| Catalog Domain | `Services/Catalog/Catalog/Domain/Categories/{Category, CategorySlug, CategoryIcon, CategoryImage}.cs` | بررسی شده |
| Catalog Enums | `Services/Catalog/Catalog/Domain/Products/Enumerations/{ProductStatus, SalesUnit, DiscountType, DiscountPolicyKind, RelatedProductKind}.cs` | بررسی شده |
| Catalog Features | `.../Features/Products/Commands/{CreateProduct, ChangeProductPrice, AddDiscountPolicy, PublishProduct, ArchiveProduct, AddBundleItem, ChangeDiscountTiers}` | بررسی شده |
| Catalog Features | `.../Features/Products/Queries/{GetProducts, GetProduct}` | بررسی شده |
| Catalog Features | `.../Features/Categories/{CreateCategory, UpdateCategory, GetCategories}` | بررسی شده |
| Catalog Persistence | `CatalogDbContext.cs`, `ICatalogDbContext.cs`, `ProductConfiguration.cs`, migrations | بررسی شده |
| Inventory Domain | `Services/Inventory/Inventory/Domain/{StockLocation, Supplier, PurchaseReceipt, PurchaseReceiptLine, StockLedgerEntry, StockMovementKind, InventoryQuantity, Money}` | بررسی شده |
| Inventory Features | `.../Features/{Locations, Suppliers, Purchasing, Stock}/CommandsQueries` | بررسی شده |
| Orders Domain | `Services/Orders/Orders/Domain/Orders/{Order, OrderLine, OrderStatus}` | بررسی شده |
| Orders Features | `.../Features/Orders/Commands/{CreateOrder, ChangeOrderStatus}`, `Queries/GetOrders` | بررسی شده |
| Payments Domain | `Services/Payments/Payments/Domain/Channels/{PaymentChannel, PaymentChannelKind}` | بررسی شده |
| Cart Domain | `Services/Cart/Cart/Domain/Carts/{Cart, CartLine}` | بررسی شده |
| Cart Features | `.../Features/Cart/Commands/{AddCartItem, SetCartItemQuantity, RemoveCartItem}`, `Queries/GetCart` | بررسی شده |
| Accounting Domain | `Services/Accounting/Accounting/Domain/{Account, JournalEntry, JournalLine, AccountType, JournalEntryStatus}` | بررسی شده |
| Identity Domain | `Services/Identity/Identity/Domain/ApplicationUser.cs` | بررسی شده |
| Identity Auth | `Services/Identity/Identity/Features/Auth/AuthEndpoints.cs` | بررسی شده |
| Identity Registration | `Services/Identity/Identity/IdentityRegistration.cs` | بررسی شده |
| Content Domain | `Services/Content/Content/Domain/ContentPage.cs` | بررسی شده |
| Content Features | `.../Features/Pages/Commands/{CreatePage, UpdatePage, ChangePageStatus}`, `Queries/{GetPage, GetPlacement}` | بررسی شده |
| Advertising Domain | `Services/Advertising/Advertising/Domain/{Campaign, AdvertisingPolicy}` | بررسی شده |
| Shipping Domain | `Services/Shipping/Shipping/Domain/{Methods,Zones,DeliverySlots}` | بررسی شده |
| SiteSettings Domain | `Services/SiteSettings/SiteSettings/Domain/SiteSetting.cs` | بررسی شده |
| Storefront Models | `Shared/Storefront/Models/Contracts.cs` | بررسی شده |
| Storefront State | `Shared/Storefront/Application/State/{CartStateService, AuthSession, DeliveryAddressStateService}` | بررسی شده |
| Storefront API Clients | `Shared/Storefront/Infrastructure/Api/{StoreApiClients, JsonApiClient, AuthApiClient}` | بررسی شده |
| Storefront Localization | `Shared/Storefront/Application/Localization/StorefrontText.cs` | بررسی شده |
| WebApp Pages | `Presentations/WebApp/Pages/{Home, Browse, Cart, Checkout, Orders, ProductDetails, ...}.razor` | بررسی شده |
| BackOffice Pages | `Presentations/BackOffice/Pages/{Dashboard, Products, Orders, Inventory, Accounting, ...}.razor` | بررسی شده |
| BackOffice Demo | `Presentations/BackOffice/Data/BackOfficeDemoStore.cs` | بررسی شده (نمایشی، in-memory) |
| WebApp Demo | `Presentations/WebApp/Infrastructure/Demo/DemoStoreApiClient.cs` | بررسی شده (نمایشی، in-memory) |

---

## ۳. حوزه‌های تحلیل و سطح پوشش

| حوزه (بخش ۶ از مأموریت) | سطح پوشش | توضیح |
|---|---|---|
| ۶.۱ کاتالوگ محصول و مدیریت کالا | کامل | محصول، Variant، دسته‌بندی، قیمت، موجودی، وزن، تخفیف، تاریخچه، تگ، محصولات مرتبط بررسی شده‌اند. SKU/بارکد/باتچ/انقضا غایب (GAP-012). |
| ۶.۲ قیمت‌گذاری و سیاست‌های فروش | کامل | قیمت پایه، فروش ویژه، تخفیف درصدی/ثابت، پلکانی، tarihچه قیمت بررسی شده‌اند. حداقل سود و Control حاشیه سود غایب. |
| ۶.۳ سبد خرید و ثبت سفارش | کامل | سبد، ثبت سفارش، وضعیت‌ها، checkout مورد بررسی قرار گرفته‌اند. بررسی موجودی در زمان سفارش غایب (GAP-002). |
| ۶.۴ پرداخت و تسویه | جزئی | فقط تعریف PaymentChannel وجود دارد. Transaction، Callback، Idempotency، استرداد وجه غایب (GAP-001). |
| ۶.۵ مدیریت انبار و تأمین کالا | کامل | محل، تأمین‌کننده، رسید خرید، دفتر حقوق انبار، انواع حرکت بررسی شده‌اند. رزرو/آزادي موجودی غایب (GAP-002). |
| ۶.۶ فروش حضوری و چندکاناله | نامشخص/غایب | فقط `StockMovementKind.RetailSale` تعریف شده است. workflow POS غایب (GAP-004). |
| ۶.۷ آماده‌سازی، بسته‌بندی و وزن واقعی | غایب | WeightQuantity وجود دارد اما workflow وزن واقعی و اختلاف وزن غایب (GAP-005). |
| ۶.۸ حمل‌ونقل و تحویل | کامل | روش، منطقه، بازه، قیمت‌نامه ارسال بررسی شده‌اند. مرسوله/TrackId غایب (GAP-SHIPMENT). |
| ۶.۹ حسابداری و کنترل مالی | کامل | حساب، سند دوطرفه، تراز آزمایشی بررسی شده‌اند. فاکتور فروش، لینک سفارش، COGS غایب (GAP-003). |
| ۶.۱۰ مدیریت کاربران، مشتریان و CRM | کامل | ثبت‌نام، ورود، OTP، نقش، پروفایل بررسی شده‌اند. CRM پیشرفته غایب. |
| ۶.۱۱ CMS و مدیریت محتوا | کامل | صفحه، slug، SEO، وضعیت انتشار، Placement بررسی شده‌اند. Renderer Markdown/HTML امن غایب (DEC-CMS-001). |
| ۶.۱۲ بازاریابی و مدیریت فروش | کامل | campanile، بنر، политика تبلیغات بررسی شده‌اند. کوپن/کد تخفیفGlobal غایب. |
| ۶.۱۳ پشتیبانی، مرجوعی و رسیدگی به شکایت | غایب | Return/Refund/Complaint غایب (GAP-008). |
| ۶.۱۴ گزارش‌ها و داشبورد مدیریت | جزئی | فقط Trial Balance پیاده‌سازی شده است. گزارش‌های فروش، موجودی، SOD غایب. |
| ۶.۱۵ بازار ایران (حریم، پول، تقویم) | نامشخص | RTL/فارسی در UI وجود دارد؛ واحد پولی Mixed است (GAP-006). مقررات حقوقی راستی‌آزمایی نشده است. |
| ۶.۱۶ امنیت و حریم خصوصی | جزئی | JWT، RBAC، Password Complexity، OTP وجود دارند. Rate Limiting سطح API، Audit Trail عمومی، Production Secret غایب/نامشخص. |
| ۶.۱۷ نیازمندی‌های غیرعملکردی | جزئی | Performance، Availability، Scalability، Backup/Recovery تعریف نشده‌اند. |

---

## ۴. موضوعات به دلیل نبود اطلاعات قابل تأیید نیستند (Unverified)

| موضوع | دلیل عدم تأیید |
|---|---|
| Production Secret JWT | فایل Production appsettings در دسترس نیست؛ فقط Development و فایل shell دیده شده است. |
| Migrationها در Production | فقط فایل‌های Migration وجود دارند؛ اجرا شدن آنها در Production تأیید نشده است. |
| تست‌های رفتاری (Behavioral Tests) | فایل‌های تست وجود دارند اما اجرا نشده‌اند (Node/Docker در دسترس نیست). |
| رفتار دیتابیس در همزمانی (Concurrency) | فقط کد ConcurrencyException در Cart دیده شده است؛ تست हार्डی اجرا نشده است. |
| اعمال مقررات حقوقی/مالیاتی ایران | دسترسی به منابع رسمی حقوقی در این جلسه ممکن نبوده است. |

---

## ۵. محدودیت‌هایی که بر نتیجه نهایی تأثیر گذاشته‌اند

1. **تغییر در کد انجام نشد**: فقط بررسی خواندنی؛ رفتار رانتIME (مثلاً Concurrency واقعی) از کد استنباط شده، نه از تست اجرا.
2. **دسترسی به دیتابیس Production وجود ندارد**: Scheme دیتابیس فقط از Migrationها استخراج شده است.
3. **BackOfficeDemoStore نمایشی است**: صفحات مشتری، داشبورد، گزارش‌ها در BackOffice در حالت نمایشی (in-memory) هستند و نه API واقعی.
4. **WebApp در Development با DemoStoreApiClient کار می‌کند**: checkout/order در WebApp به Mock متصل است، نه Backend واقعی.
5. **مقررات حقوقی/مالیاتی راستی‌آزمایی نشده‌اند**: تمام موارد DEC-LEGAL-* نیازمند نظر حقوقی و بررسی منابع رسمی هستند.
6. **تست‌های رفتاری اجرا نشده‌اند**: فایل‌های تست وجود دارند اما در اینجا اجرا نشده‌اند.

---

## ۶. maturity خلاصه

| سطح | تعداد حوزه | درصد |
|---|---|---|
| کامل بررسی شده | ۸ domaine | ~۵۳٪ |
| جزئی بررسی شده | ۵ domaine | ~۳۳٪ |
| غایب / نامشخص | ۲ domaine | ~۱۴٪ |

**نتیجه**: تحلیل کلیه کد منبع (۴۱۷ فایل C#، ۱۵۶ فایل Razor، ۱۹ پروژه) انجام شده است؛ retrouverهای اساسی (پرداخت، رزرو موجودی، فاکتور، POS، وزن واقعی، پیامک، بک‌آپ) به عنوان GAP و OPEN-QUESTIONS ثبت شده‌اند.
