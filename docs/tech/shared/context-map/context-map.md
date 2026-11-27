# Context Map — OnlineShop

نقشهٔ bounded contextها و مرزهای معماری مبتنی بر **شواهد موجود در کد** (۲۰۲۶-۱۱-۱۱).
برچسب‌ها: **Observed** = در کد اثبات شده؛ **Proposed** = پیشنهادی و هنوز اجرا نشده.
این سند contractها یا رفتارها را اختراع نمی‌کند؛ هر ردیف یک مسیر شواهد دارد.

- معماری میزبان: Modular Monolith با composition root واحد در `Presentations/Api` (شواهد: `OnlineShop.slnx`، `Presentations/Api/Api.csproj` رفرنس ۱۲ ماژول، `Presentations/Api/Registration.cs`).
- هیچ ماژولی به ماژول دیگر ProjectReference ندارد؛ همه فقط به `Shared/Shared` وابسته‌اند (شواهد: `Services/*/*/*.csproj`).

## ۱. Contextها و مالکیت

| Context (ماژول) | مسئولیت تجاری | Aggregateها/دادهٔ مالک | Schema/DB | شواهد |
| --- | --- | --- | --- | --- |
| **Catalog** | تعریف کالا، دسته، قیمت، سیاست تخفیف، رسانه، bundle، tag، مرتبط‌ها | `Product`, `Category` + child entities | `CatalogDbContext`؛ schema `Catalog` | `Services/Catalog/Catalog/Domain/…`, `Persistence/CatalogDbContext.cs`, `Persistence/Configurations/Products/ProductConfiguration.cs` |
| **Inventory** | مکان‌های نگهداری (فروشگاه/منزل/انبار)، تأمین‌کننده (بنکدار/تولیدکننده)، رسید خرید/فاکتور، دفتر موجودی immutable | `StockLocation`, `Supplier`, `PurchaseReceipt`(+Line), `StockLedgerEntry` | `InventoryDbContext`؛ schema `Inventory` | `Services/Inventory/Inventory/Domain/…`, `Persistence/InventoryDbContext.cs` |
| **Orders** | سفارش customer/backoffice، خطوط سفارش، وضعیت، idempotency | `Order`(+`OrderLine`) | `OrdersDbContext` + `Migrations` | `Services/Orders/Orders/Domain/Orders/Order.cs`, `Features/Orders/Commands/CreateOrder/CreateOrderHandler.cs` |
| **Cart** | سبد خرید سرور-محور (anon با `X-Cart-Id`) | `Cart`(+`CartLine`) | `CartDbContext` + `Migrations` | `Services/Cart/Cart/Domain/Carts/Cart.cs`, `Features/Cart/CartEndpointSupport.cs`, `Shared/Storefront/Infrastructure/Api/StoreApiClients.cs:28-33` |
| **Payments** | ثبت کانال پرداخت (فقط پیکربندی کانال؛ بدون تراکنش/درگاه) | `PaymentChannel` | `PaymentsDbContext` + `Migrations` | `Services/Payments/Payments/Domain/Channels/PaymentChannel.cs`, `Features/Channels/…` |
| **Accounting** | دفتر کل، سند دوطرفه، تراز آزمایشی | `Account`, `JournalEntry`(+`JournalLine`) | `AccountingDbContext` + `Migrations` | `Services/Accounting/Accounting/Domain/Accounts|Journals/…`, `Features/Journals/Queries/GetTrialBalance/…` |
| **Identity** | کاربر، نقش، JWT، OTP، policies؛ issuer سراسری | `ApplicationUser` (ASP.NET Identity) | `IdentityDbContext` + `Migrations` | `Services/Identity/Identity/IdentityRegistration.cs` (policies: `BackOffice`, `Customer`, `CustomerOrBackOffice`, `AdminOnly` + FallbackPolicy), `Features/Auth/AuthEndpoints.cs` |
| **Engagement** | علاقه‌مندی/wishlist کاربر و نظرات محصول | `CustomerFavorite`, `ProductComment` | `EngagementDbContext` + `Migrations` | `Services/Engagement/Engagement/Domain/…`, `Features/Favorites/FavoriteEndpoints.cs`, `Features/Comments/CommentEndpoints.cs` |
| **Content** | صفحات CMS، مقالات، slug/SEO، placement عمومی | `ContentPage` | `ContentDbContext` (پوشهٔ Migrations دیده نشد) | `Services/Content/Content/Domain/ContentPage.cs`, `Features/Pages/…` |
| **Advertising** | کمپین‌های تبلیغاتی بنر + policy + tracking impression/click | `Campaign`, `AdvertisingPolicy` | `AdvertisingDbContext` (پوشهٔ Migrations دیده نشد) | `Services/Advertising/Advertising/Domain/Campaign.cs`, `Features/AdvertisingEndpoints.cs` |
| **Shipping** | روش‌های ارسال، مناطق، بازهٔ تحویل، محاسبهٔ هزینهٔ ارسال | `ShippingMethod`, `ShippingZone`, `DeliverySlot` در `Domain/Methods`, `Domain/Zones`, `Domain/DeliverySlots` | `ShippingDbContext : EfDbContext`، `IShippingDbContext` محلی و Migrations موجود | `Services/Shipping/Shipping/Domain`, `Services/Shipping/Shipping/Features`, `Services/Shipping/Shipping/Persistence` |
| **SiteSettings** | تنظیمات یک‌رشته‌ای سایت (متا، برند، فوتر، maintenance، اسکریپت‌ها) | `SiteSetting` | `SiteSettingsDbContext` (پوشهٔ Migrations دیده نشد) | `Services/SiteSettings/SiteSettings/Domain/SiteSetting.cs`, `Features/SiteSettingsEndpoints.cs` |

### کتابخانه‌ها/میزبان‌ها (context تجاری مستقل نیستند)
- **Shared** — seedwork (`Entity/AggregateRoot/IReadDbContext/IWriteDbContext/EfDbContext`)، `Currency` به‌عنوان مفهوم kernel مشترک، و **contracts بین‌ماژولی** (`Shared/Shared/Contracts/`).
- **Storefront** — UI kit + کامپوننت‌های فروشگاه + typed HTTP clients؛ مصرف‌کنندهٔ API است، سرویس بک‌اند ندارد (`Shared/Storefront/Infrastructure/Api/StoreApiClients.cs`).
- **Api** — composition root: ثبت persistence همهٔ ماژول‌ها + map endpointها + CORS + exception handling (`Presentations/Api/Registration.cs`, `Program.cs`).
- **WebApp.React** — فروشگاه مشتری با React + TypeScript، از مسیرهای عمومی `/api/*` مصرف می‌کند (`Presentations/WebApp.React/src/api/`). پروژهٔ Blazor `Presentations/WebApp` حذف شده است.
- **backoffice.react** — پنل ادمین React + TypeScript با یک فایل اکشن به ازای هر اندپوینت ادمین (`Presentations/backoffice.react/src/api/resources/*/actions/*.ts`). پروژهٔ Blazor `Presentations/BackOffice` و کتابخانهٔ `Shared/Storefront` حذف شده‌اند.

## ۲. ادغام‌های Observed

| جهت | مکانیزم | شواهد |
| --- | --- | --- |
| Api → ۱۲ ماژول | ProjectReference + DI (`Add<X>Persistence/Features`) + `Map<X>Endpoints` | `Presentations/Api/Api.csproj`, `Registration.cs:35-73, 91-107` |
| Orders → **Catalog** | Contract در Shared: `IProductSnapshotReader` (Provider=Catalog, Consumer=Orders) | `Shared/Shared/Contracts/CatalogProductSnapshot.cs`; registration: `Services/Catalog/Catalog/Registration.cs:47`; مصرف: `CreateOrderHandler.cs:28-41` |
| Orders → **Shipping** | Contract `IShippingQuoteReader` (Provider=Shipping, Consumer=Orders) | `Services/Shipping/Shipping/Registration.cs` (registration)، `CreateOrderHandler.cs:50-56` |
| Cart → **Catalog** | همان `IProductSnapshotReader` برای اعتبار مقدار/قیمت | `Services/Cart/Cart/Features/Cart/Commands/AddCartItem/AddCartItemEndpoint.cs:14` |
| Orders/Cart/Accounting/… → **Identity** | فقط JWT claims (`ClaimTypes.NameIdentifier` → CustomerId)؛ هیچ ماژولی به tables هویت وصل نیست | `CreateOrderHandler.cs:16-25`, `Engagement`/`Cart` handlers, `SiteSettingsEndpoints.cs` (actorId) |
| Orders → Shipping/Payments/Channel | Primitive-GUID references بدون FK/navigation | `CreateOrderRequest.cs`, `Order.SetShipping/SetPaymentChannel` (`Domain/Orders/Order.cs`) |
| Orders → **Inventory** | Contract `IInventoryReservationService` (Provider=Inventory, Consumer=Orders) | `Services/Inventory/Inventory/Features/Stock/InventoryReservationService.cs`؛ ثبت در `Registration.cs`؛ مصرف در `CreateOrderHandler.cs` و `ChangeOrderStatusHandler.cs` |
| Catalog → **Inventory** | Contract `IStockAvailabilityReader` برای نمایش موجودی قابل فروش | `Services/Inventory/Inventory/Features/Stock/StockAvailabilityReader.cs`؛ مصرف در `GetProductsHandler.cs` و `GetProductHandler.cs` |
| Payments → **Orders** | Contracts `IOrderPaymentReader` و `IOrderPaymentSettler` (Provider=Orders, Consumer=Payments) | `Services/Orders/Orders/Features/Orders/OrderPaymentReader.cs`, `OrderPaymentSettler.cs`؛ مصرف در `StartPaymentEndpoint.cs` و `ConfirmPaymentEndpoint.cs` |
| Inventory → Catalog | `CatalogProductId` محلی (value object) بدون رفرنس به Catalog | `Services/Inventory/Inventory/Domain/Shared/StronglyTypeds/InventoryIds.cs` |
| Advertising → Content/Product | پارامترهای `contentPageId`/`productId` در query placement؛ اعتبارسنجی بین‌context انجام نمی‌شود | `Shared/Storefront/Infrastructure/Api/StoreApiClients.cs:40-46`, `Services/Advertising/Advertising/Features/AdvertisingEndpoints.cs:15` |
| Storefront → API | `fetch` با یک فایل اکشن به ازای هر اندپوینت | `Presentations/WebApp.React/src/api/resources/*/actions/*.ts` |
| WebApp.React → API | `fetch` با یک فایل اکشن به ازای هر اندپوینت و رفرش یک‌بارهٔ توکن | `Presentations/WebApp.React/src/api/client.ts`, `src/api/resources/*/actions/*.ts` |
| BackOffice → API | `fetch` + Bearer token با رفرش یک‌بارهٔ توکن به `/api/admin/*` | `Presentations/backoffice.react/src/api/client.ts`, `src/api/resources/*/actions/*.ts` |
| Domain events (درون‌فرآیندی) | `EfDbContext` پس از `SaveChanges` رویدادها را dispatch می‌کند؛ **هیچ `IDomainEventHandler<>` ثبت‌شده‌ای در کل solution وجود ندارد** | `Shared/Shared/Seedwork/Database/EfDbContext.cs:16-40`, `DomainEvents.cs`; جست‌وجوی `IDomainEventHandler` فقط Shared و تست را نشان می‌دهد |
| Currency سراسری | `CurrencyOptions` (Display/.payment=TOM/IRR) → singleton `Currency` تزریق‌شده در Cart/Orders/Catalog | `Presentations/Api/Registration.cs:30-31`, `Services/Cart/Cart/Domain/Carts/Cart.cs:19` |

**قاعدهٔ یکپارچگی غالب:** Primitive GUID + Snapshot/Contract در `Shared/Contracts`؛ بدون ProjectReference بین ماژول‌ها؛ بدون navigation/FK فیزیکی بین contextها (تنها FKهای schema داخلی خود ماژول).

## ۳. دیاگرام Observed

```mermaid
flowchart TB
  classDef ui fill:#fce4ec,stroke:#880e4f;
  classDef host fill:#fff3e0,stroke:#e65100;
  classDef svc fill:#e1f5fe,stroke:#01579b;
  classDef lib fill:#e8f5e9,stroke:#1b5e20;

  WebAppReact[WebApp.React]:::ui --> Api:::host
  BackOffice:::ui --> Api
  Storefront[Storefront UI lib]:::lib
  Storefront -.-> BackOffice

  subgraph Services
    Catalog:::svc
    Inventory:::svc
    Orders:::svc
    Cart:::svc
    Payments:::svc
    Accounting:::svc
    Identity:::svc
    Engagement:::svc
    Content:::svc
    Advertising:::svc
    Shipping:::svc
    SiteSettings:::svc
  end

  Api --> Services
  Orders -- IProductSnapshotReader --> Catalog
  Cart -- IProductSnapshotReader --> Catalog
  Orders -- IShippingQuoteReader --> Shipping
  Inventory -. CatalogProductId (primitive) .-> Catalog
  Orders -. Shipping/Payment Channel GUIDs .-> Payments
  Orders -. JWT claims .-> Identity
```

## ۴. روابط Proposed (هنوز اجرا نشده‌اند)

| پیشنهاد | وضعیت فعلی | شواهد خلأ |
| --- | --- | --- |
| **Inventory reservations** برای سفارش‌ها (`IInventoryReservationService`) | پیاده‌سازی‌شده: رزرو در تراکنش Serializable، آزادسازی در لغو/انقضا، مصرف در پرداخت | `Services/Inventory/Inventory/Features/Stock/InventoryReservationService.cs`, `Domain/Stock/StockReservation.cs` |
| **Posting حسابداری خودکار** از فروش/رسید خرید (event handler) | Journal entries فقط از BackOffice دستی ثبت می‌شوند؛ هیچ consumer رویدادی نیست | `Services/Accounting/Accounting/Features/Journals/…`, dispatch بدون handler |
| **اتصال درگاه پرداخت واقعی/تراکنش** | تراکنش، شروع پرداخت و callback امضاشده پیاده شده؛ درگاه فعلی `SimulatedPaymentGateway` است و برای پروداکشن باید `IPaymentGateway` با درگاه واقعی جایگزین شود | `Services/Payments/Payments/Domain/Transactions/PaymentTransaction.cs`, `Infrastructure/PaymentGateway.cs` |
| **Promotions module** | Storefront endpoint `api/promotions` را مصرف می‌کند؛ هیچ ماژولی آن را map نکرده (کامپوننت `PromotionalBanner` رهاشده) | `Shared/Storefront/StorefrontOptions.cs:16` + نبود route در grep Services |
| **Customer addresses** | `DeliveryLocationSelector` با `api/addresses`؛ هیچ module آن را ندارد (zones متعلق به Shipping و نقش متفاوت دارد) | `Shared/Storefront/Components/Store/Checkout/DeliveryLocationSelector.razor` |
| **Legacy `api/delivery/slots`** | جایگزین واقعی `api/shipping/slots` است؛ client قدیمی `GetSlotsAsync` همچنان موجود | `StoreApiClients.cs:51` |

## ۵. مرزها: نقض‌ها، ابهامات و اقدامات بعدی

| # | یافته | نوع | شدت | شواهد | اقدام پیشنهادی |
| --- | --- | --- | --- | --- | --- |
| 1 | **رمز عبور SQL در فایل tracked** (`appsettings.Development.json` شامل server/user/secret به‌صورت plaintext؛ مقدار اینجا ذکر نمی‌شود)؛ `UserSecretsId` قبلاً تعریف شده | ریسک امنیتی/مرز پیکربندی | بالا | `Presentations/Api/appsettings.Development.json` (خط ConnectionStrings) | چرخش رمز، انتقال به user-secrets/env، پاک‌سازی تاریخچهٔ git |
| 2 | همهٔ ۱۲ context در **مigrations یکسان نیستند** (Content/Advertising/Shipping/SiteSettings پوشهٔ `Migrations` ندارند) ولی `Add<X>Persistence` فعال‌اند؛ نحوهٔ provisioning جداول این چهار ماژول نامعلوم | ابهام استقرار | بالا | پوشه‌های `Services/*/Persistence`؛ `Program.cs:27-42` | بررسی EnsureCreated یا migration عقب‌افتاده |
| 3 | `AddSeedworkDbContext` همچنان `IReadDbContext/IWriteDbContext/IUnitOfWork` سراسری را برای **هر ۱۲ context** register می‌کند (last-wins)؛ مصرف‌کنندهٔ فعلی ندارد ولی trap خطرناک است | نقض بالقوهٔ مرز | متوسط | `Shared/Shared/Seedwork/Database/Registration.cs:16-18`؛ نبود مصرف‌کننده در `Services/*` | حذف binding سراسری یا scoped per-module |
| 4 | Auto-migrate در startup (`Database:MigrateOnStartup`) برای prod ناامن است (خود roadmap هم flag کرده) | عملیات | متوسط | `Presentations/Api/Program.cs:34-42` | migration برون‌فرآیندی |
| 5 | Domain events dispatch می‌شوند اما **صفر handler** → رویدادهای تولیدی (`PurchaseReceiptReceived`، `ProductCreated`, `CategoryCreated`) مصرف نمی‌شوند | شکاف یکپارچگی | متوسط | `DomainEventDispatcher` + grep `IDomainEventHandler` | یا outbox/subscription یا حذف publish تا نیاز واقعی |
| 6 | Cart/Orders customer binding: customer id از claim؛ هیچ contract مشترک «customer» بین Engagement/Cart/Orders تعریف نشده — هم‌سانی id فقط به token وابسته | قابل قبول ولی مستند نهایی نشده | کم | `CreateOrderHandler.cs:16`, `Engagement endpoints` | glossary + تست integration |
| 7 | `Orders.SetPaymentChannel` وجود channel را در Payments **بررسی نمی‌کند** (channel id اعتبارسنجی‌نشده) | شکاف سازگاری | متوسط | `Domain/Orders/Order.cs`, نبود reader مشترک | `IPaymentChannelSnapshotReader` contract |
| 8 | `Advertising` کمپین با `contentPageId/productId` نامعتبر هم قابل target است | سازگاری بین context | کم | `AdvertisingEndpoints.cs:15` | snapshot readers |
| 9 | Storefront هنوز components/contract رهاشده دارد (`Promotions`, `Addresses`, `DeliverySlots`) درحالی‌که UI جدید (AdBanner/Shipping) وصل است — مرز کتابخانهٔ UI نامشوش | بدهی فنی UI | کم | `StorefrontOptions.cs`, `Pages/ContentPage.razor` | حذف یا map کردن endpoints |
| 10 | در `appsettings.json` تولید، `ConnectionStrings` نیست و توپولوژی DB prod (یک DB مشترک یا دیتابیس مجزا به‌ازای module) در repo مستند نشده | ابهام | متوسط | `Presentations/Api/appsettings.json` | سند استقرار (DEPLOYMENT.md) با matrix schema→DB |

## ۶. شناسه‌های Primitive بین context (فرهنگ کوتاه)

| شناسه | مالک (owner) | مصرف‌کننده(ها) | مکانیزم |
| --- | --- | --- | --- |
| `CatalogProductId` | Catalog | Orders (`CatalogProductId.From(product.ProductId)`)، Inventory (VO)، Engagement (wishlist productId)، Cart | GUID primitive / VO محلی |
| Customer `Guid` (NameIdentifier claim) | Identity | Orders، Engagement، Cart (merge احتمالی)، SiteSettings actor | JWT claims |
| `ShippingMethod/Zone/Slot Id` | Shipping | Orders | GUID primitive در request |
| `PaymentChannelId` | Payments | Orders | GUID primitive (بدون اعتبارسنجی — بند ۷ جدول قبل) |
| `ContentPageId` | Content | Advertising, Storefront AdBanner | query param |

## ۷. مرجع مستندات مرتبط

- `docs/business/diagrams/context.mmd` (نسخهٔ نیازمندی، پیش از این ممیزی)
- `docs/tech/architecture/MODULAR-MONOLITH-VSA-ROADMAP-fa-IR.md` (یافته‌های هم‌را با این سند)
- `Services/Inventory/Inventory/README.md`، `Shared/Storefront/README.md`
