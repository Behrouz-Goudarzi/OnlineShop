# SRS-fa-IR.md

> **Software Requirements Specification — فروشگاه آنلاین مواد غذایی (OnlineShop)**  
> زبان سند: فارسی. اصطلاحات تخصصی انگلیسی هنگام اولین استفاده در پرانتبزی آمده‌اند.

---

## فصل ۱: صفحه مشخصات سند

|.Field|مقدار|
|---|---|
|**نام محصول**|OnlineShop — فروشگاه اینترنتی مواد غذایی (حبوبات، ادویه‌جات، لبنیات، نانوخبز، مواد grocery)|
|**نسخه سند**|1.0 (نهایی برای تحلیل)|
|**تاریخ تهیه**|۱۴۰۵/۰۸/۰۱ (تاریخ شمسی) — ۲۰۲۶/۱۰/۲۲|
|**وضعیت سند**|Draft — برای بررسی و تأیید صادراً صادر شده است|
|**دامنه بررسی**|کل Solution OnlineShop شامل ۱۳ سرویس Backend، API सम composition، دو میزبان Blazor WASM (WebApp، BackOffice)، کتابخانه Storefront، Shared Kernel و تست‌ها|
|**منابع بررسی**|کد منبع C# (417 فایل)، Razor (156 فایل)، Fایل‌های csproj (19)، Migrationهای EF Core، فایل appsettings.json، فایل OnlineShop.slnx، README.md، فایل .opencode/context/PROJECT.md، فایل‌های localization، فایل‌های پیکربندی API، مدل‌های دیتابیس استخراج‌شده از Migrationها|
|**محدودیت‌های تحلیل**|تغییر در کد انجام نشده است؛ فقط بررسی خواندنی. دسترسی به دیتابیسِ испол produced (Production) وجود ندارد. موارد حقوقی/مالیاتی immature هستند و نیازمند راستی‌آزمایی exterior هستند. Some UI pages are demo-only (BackOfficeDemoStore) و persisted نیستند.|
|**مخاطبان سند**|تیم توسعه، تحلیلگر کسب‌وکار، مدیریت محصول، QA، طراح UI/UX، DevOps، مسئول امنیت، صاحب کسب‌وکار|
|**تاریخ آخرین بازبینی**|۱۴۰۵/۰۸/۰۱|

---

## فصل ۲: خلاصه مدیریتی

### ۲.۱ هدف محصول
ایجاد یکPlatform تجارت الکترونیک Materials غذایی که فروش وزنی (بر حسب گرم/کیلوگرم)، تعدادی (عدد) و بسته‌بندی‌شده را در کانال آنلاین پوشش دهد و علاوه بر آن امکان فروش حضوری، مدیریت انبار، حسابداری doublet-entry، تخفیف، کارمزد، حمل‌ونقل و پ neurologist محتوای ingestible فراهم نماید.

### ۲.۲ مسئله کسب‌وکار
بازاری مواد غذایی فله‌ای و بسته‌ای در بازار هدف نیازمند درستی در محاسبه وزن، قیمت و موجودی، ردیابی provenance و مطابقت با مقررات فروش مواد غذایی است. پروژه فعلی مدل دامنه غنی برای کتالـــگ دارد اما goalkeeperهای حیاتی مانند تراکنش پرداخت، بررسی موجودی در زمان سفارش، ansatz فاکتور و Sales POS غایب است.

### ۲.۳ ارزش پیشنهادی
- فروش materials غذایی باूनیت‌های مختلف (گرم، عدد، بسته، پکیج)
- سبد خرید سرور-م kres authoritative (server-authoritative)
- péniszيمقراطی: تخفیف پلکانی و kampanili
- حسابداری doublet-entry (حساب، سند، تراز آزمایشی)
- مدیریت انبار با دفتر حقوق انبار (Stock Ledger) و رسید خرید
- پنل مدیریت (BackOffice) برای کالا، انبار، سفارش، تبلیغات، محتوا و تنظیمات

### ۲.۴ وضعیت فعلی پروژه
- .NET 10، C#، Modular Monolith با Vertical Slice Architecture، CQRS/CQS، Minimal API، Blazor WebAssembly
- ۱۳ سرویس Bounded Context: Catalog, Inventory, Accounting, Orders, Payments, Cart, Identity, Engagement, Content, Advertising, Shipping, SiteSettings + Shared Kernel + Storefront UI library
- API sample-only برای بخش‌های Retail (فقط Read محصول و دسته‌بندی فعال است؛ cart/order/payment/address/delivery در Backend endpoint واقعی ندارند، DemoStoreApiClient به جای آن در WebApp استفاده می‌شود)
- دیتابیس‌های جداگانه SQL Server در هر سرویس (Schema-per-service)
- احراز هویت JWT با Refresh token، نقش‌های Customer/BackOffice/Admin

### ۲.۵ شکاف‌های کلیدی
1. **پرداخت**: فقط PaymentChannel وجود دارد، Transaction/Process دهنده پرداخت غایب است.
2. **موجودی**:Stock Ledger وجود دارد اما Reservation/Release و prevent overselling غایب است.
3. **فاکتور/حسابداری فروش**: Journal doublet-entry وجود دارد اما لینک سفارش→فاکتور→صورتحساب غایب است.
4. **فروش حضوری (POS)**: StockMovementKind.RetailSale تعریف شده اما UI/Workflow فروش حضوری غایب است.
5. **وزن واقعی vs درخواستی**: مدل WeightQuantity وجود دارد اما 워크فلو بازپرداخت اختلاف وزن غایب است.
6. **Skill ambiguous**: قیمت USD vs تومان در UI (hardcoded در Cart و Catalog response).

### ۲.۶ ریسک‌های اصلی
- فروش بیش از موجودی (no inventory reservation)
- تفاوت قیمت بین سبد و پرداخت (no price snapshot at checkout)
- перевод numerary hardcoded "USD" در Cart در حالی که بازار ایران تومان/ریال است
- عدم Idempotency در Callback پرداخت (چون Transaction غایب است)
- عدم Audit Trail در تغییرات قیمت و موجودی

### ۲.۷ تصمیم‌های مهم مورد نیاز
1.DEC-CUR-001: واحد پولی رسمی (تومان یا ریال) و نرخ تبدیل را تعیین کند.
2.DEC-PAY-001: درگاه پرداخت ایران (شاپرک، pepper،نام اختصاری که استفاده شود) را انتخاب کند.
3.DEC-INV-001:Policy رزرو موجودی (سخت وarylاز یا نرم) را تعریف کند.
4.DEC-FIN-001:سطح حسابداری (operational reports vs double-entry GL) را قطعی کند.
5.DEC-LEGAL-001: قوانین displaysه مواد غذایی، فاکتور الکترونیکی و zpief را تأیید کند.

---

## فصل ۳: معرفی محصول و محدوده

### ۳.۱ اهداف
- فروش مواد غذایی آنلاین با پشتیبانی از وزن، تعداد و بسته.
- مدیریت کامل کتالــگ، قیمت، تخفیف، موجودی، سفارش و ارسال.
- حسابداری و گزارش‌گیری مالی برای کنترل حاشیه سود و تسویه.
- CMS برای صفحات محتوایی و SEO.
- پنل مدیریت برای عملیات کارکنان.

### ۳.۲ دامنه داخل محصول
- مدیریت محصول، دسته‌بندی، تگ، محصولات مرتبط، تصویر.
- تعریف واحد فروش (گرم، عدد، بسته، پکیج) و سياسة قیمت (قیمت پایه، حداقل سفارش، گام افزایش، تخفیف پلکانی).
- ثبت دسته‌بندی کالا و محصولات منتشرشده/پیش‌نویس/بایگانی‌شده.
- سبد خرید، ثبت سفارش (Draft→Confirmed→Processing→Shipped→Delivered/Cancelled).
- روش‌های ارسال (Courier/Post/Pickup)، منطقه، بازه تحویل، قیمت‌نامه ارسال.
- کانال‌های پرداخت (OnlineGateway, PosCash, PosWelfare) — تعریف کانال بدون Transaction� процесс.
- دفتر حقوق انبار، رسید خرید، تأمین‌کننده، محل نگهداری.
- حساب‌های حسابداری، سند دوطرفه، تراز آزمایشی.
- نظرات محصول، لیست علاقه‌مندی‌ها، کمپین تبلیغاتی، بنر.
- صفحات CMS، slug، SEO، وضعیت انتشار.
- تنظیمات سایت، لوگو، متا، شبکه‌های اجتماعی، حالت نگهداری.
- احراز هویت (ثبت‌نام، ورود، OTP، رمز، پروفایل) و مجوزها (Customer/BackOffice/Admin).

### ۳.۳ محدوده خارج از محصول (در نسخه فعلی)
- تراکنش پرداخت واقعی و Callback درگاه (فقط تعریف PaymentChannel وجود دارد).
- رزرو و آزادسازی موجودی در زمان سفارش.
- فاکتور الإلكترونية و الصورتحساب وTiاست.
- فروش حضوری/POS و 쉬فت صندوق.
- وزن واقعی تخمینی-فناولي و بازپرداخت اختلاف.
- مرجوعی و استرداد وجه.
- پیامک (SMS) ارسال OTP و وضعیت سفارش (فقط definir وجود دارد، provider غایب).
- integrasy حسابداری خارجی (QuickBooks، Excel، Accounting software ایرانی).
- گزارش‌های پیشرفته و DASHBOARD executive (فقط Trial Balance دارت شده).
- بک‌آپ، بازیابی اور災هولة بازیابی (DRP).
- app storeها (App Store/Google Play) — فقط PWA وب.

### ۳.۴ ذی‌نفعان
- مشتری داخلی (Customer): جستجو، سبد خرید، سفارش،lookout حساب.
- فروشنده/کاربر BackOffice (BackOffice): مدیریت کالا، سفارش، انبار، حسابداری.
- مدیر سیستم (Admin): تنظیمات، نقش‌ها، کاربرها، برقراری سیستم.
- تأمین‌کننده (Supplier): ثبت فاکتور خرید و رسید کالا.
- اپراتور انبار: ثبت ورودی/خروجی و اصلاح موجودی.
- خدمتcarrier/پیک: مرسوله و رهگیری (مدل Shipping وجود دارد، carrier خارج از دامنه است).

### ۳.۵ فرضیات
- واحد پولی内 toman است (نیازمند تأیید DEC-CUR-001).
- دیتابیس SQL Server در هر microservice/bounded context.
- احراز هویت JWT با refresh token.
- carte session بر اساس X-Cart-Id.

### ۳.۶ محدودیت‌ها
- WebApp در حالت Production نیاز به BackendApi:BaseUrl معتبر دارد (DemoStore فقط Development).
- توکن JWT در browser storage persist نمی‌شود.
- CORS فقط پورت‌های مشخص localhost مجاز است.
- Quantity در Cart از نوع `int` است (وزن کسرانی grams پشتیبانی نمی‌شود).
- Cart.Currency hardcoded "USD".

### ۳.۷ وابستگی‌های خارجی
- دیتابیس SQL Server (per service).
- Identity: ASP.NET Core Identity + JWT.
- Payment gateway: تعریف شده اما integrasy غایب است.
- SMS provider: غایب (OTP در Development نمایش داده می‌شود).
- Shipping carrier: modello Shipping وجود دارد اما integrasy carrier غایب است.

### ۳.۸ مرز بین امکانات فعلی و آینده
امکانات فعلی به عنوان As-Is در فصل ۴ ثبت شده‌اند. امکانات پیشنهادی در فصل ۷ (To-Be) با وضعیت `Missing` یا `Proposed` مشخص شده‌اند.

---

## فصل ۴: شناخت وضع موجود (As-Is)

### ۴.۱ ساختار مخزن
Solution `OnlineShop.slnx` شامل دایرکتوری‌های زیر است:

| دایرکتوری | توضیح |
|---|---|
| `Presentations/Api` |composition root Backend .NET 10 Web API، aggregation همه سرویس‌ها |
| `Presentations/WebApp` | Blazor WASM PWA فروشگاه مشتری (Storefront) |
| `Presentations/BackOffice` | Blazor WASM PWA پنل مدیریت |
| `Services/Catalog` | کتالــگ محصول، دسته‌بندی، قیمت، تخفیف، تصویر، تگ، محصولات مرتبط |
| `Services/Inventory` | محل نگهداری، تأمین‌کننده، رسید خرید، دفتر حقوق انبار |
| `Services/Accounting` | حساب، سند دوطرفه، تراز آزمایشی |
| `Services/Orders` | سفارش، سطر سفارش، وضعیت سفارش |
| `Services/Payments` | کانال پرداخت ( OnlineGateway, PosCash, PosWelfare ) — **بدون Transaction** |
| `Services/Cart` | سبد خرید سرور-م kres authoritative |
| `Services/Identity` | کاربران، نقش‌ها، JWT، Refresh Token، OTP |
| `Services/Engagement` | علاقه‌مندی، نظر محصول |
| `Services/Content` | صفحه CMS، slug، SEO، وضعیت انتشار |
| `Services/Advertising` | کمپین تبلیغاتی، بنر، سياسة تبلیغ |
| `Services/Shipping` | روش ارسال، منطقه، بازه تحویل، قیمت‌نامه |
| `Services/SiteSettings` | تنظیمات سایت، متا، شبکه‌های اجتماعی، نگهداری |
| `Shared/Shared` | Kernel (Result, Guard), Seedwork (Aggregate, Entity, ValueObject, DomainEvent), Contracts, Database (IUnitOfWork, DbContext registration), Web (ValidationEndpointFilter) |
| `Shared/Storefront` | کتابخانه Razor UI مشترک، API clients، State services، localization |
| `Tests/Domain.Tests` | 8 تست invariant/dispatcher |
| `Tests/Storefront.Tests` | تست‌های UI |

### ۴.۲ Moduleها و مرزها
هر سرویس یک **Bounded Context** است با دیتابیس sendiri (Schema جداگانه در SQL Server). هر سرویس شامل:
- `Domain/` (Aggregate, Entities, ValueObjects, Enumerations, StronglyTypeds, Events)
- `Features/{Commands,Queries}` (Vertical Slice: Endpoint, Handler, Request, Response, Validator)
- `Persistence/` (DbContext, Configurations, Migrations)

وابستگی‌ها: همه سرویس‌ها به `Shared/Shared` مراجعه می‌کنند. `Presentations/Api` به همه سرویس‌ها مراجعه می‌کند. سرویس‌ها به هم مراجعه **نمی‌کنند** (פרט به `CatalogProductId` که در Inventory/Orders به عنوان مرجع 외jero از Catalog استفاده می‌شود بدون FK — 참조 تقریبی است).

### ۴.۳ معماری کشف‌شده
- **Modular Monolith**: همه سرویس‌ها در یک Solution و یک Process (API) اجرا می‌شوند، اما دیتابیس و کد جداگانه دارند.
- **Vertical Slice Architecture**: هر Feature (Command/Query) یک س principio عمودی با Endpoint-Handler-Request-Response-Validator است.
- **CQRS/CQS**: خواندن و نوشتن جدا است. `IReadDbContext.Query<T>` برای خواندن، `IWriteDbContext.Set<T>` و `IUnitOfWork.SaveChangesAsync` برای نوشتن.
- **Minimal API**: بدون Controller، بدون MediatR، استفاده از `IEndpointRouteBuilder.Map*`.
- **Validation**: `ValidationEndpointFilter<TRequest>` با FluentValidation.
- **Domain Events**: `IDomainEvent` + `IDomainEventDispatcher` برایpublish رویدادها پس از `SaveChanges`.
- **Frontend**: Blazor WebAssembly PWA، ارتباط با API از طریق HttpClient،状態 (CartState, AuthSession) در سرویس‌های Scoped.
- **Authentication**: JWT Bearer (15 دقیقه)، Refresh Token (14 روز)، hashed در دیتابیس.

### ۴.۴ قابلیت‌های موجود (Evidence-based)

#### ۴.۴.1 کتالــگ (Catalog)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateProduct | `Services/Catalog/Catalog/Features/Products/Commands/CreateProduct/CreateProductEndpoint.cs` | POST `/api/catalog/products`، مجوز BackOffice، validates SalesUnit ∈ {Gram,Piece,Package,Bundle} |
| CreateBundleItem | `...Commands/AddBundleItem/...` | افزودن جز به محصول پکیجی |
| ChangeProductPrice | `...Commands/ChangeProductPrice/...` | تغییر قیمت و ثبت در PriceHistory |
| AddDiscountPolicy | `...Commands/AddDiscountPolicy/...` | تخفیف pourcentage یا fixed با تاریخ شروع/پایان و اولویت |
| Publish/Archive Product | `...Commands/PublishProduct/...`, `ArchiveProduct/...` | تغییر وضعیت Draft↔Published↔Archived |
| GetProducts (public) | `...Queries/GetProducts/GetProductsEndpoint.cs` | GET `/api/catalog/products`، AllowAnonymous،フィルتر جستجو/دسته/واحد/وضعیت/صفحه‌بندی |
| GetProduct (public/admin) | `...Queries/GetProduct/GetProductEndpoint.cs` | GET `/api/catalog/products/{id}` و `/api/admin/catalog/products/{id}` |
| Category CRUD | `...Features/Categories/...` | دسته‌بندی شجره‌ای (ParentId)، slug، icon، image |

**مدل کالا**: `Product` AggregateRoot با `QuantityPricingPolicy` (SalesUnit: Gram/Piece/Package/Bundle, pricePerUnit, minOrderQty, increment, discount tiers). `ProductPriceHistory` تاریخچه قیمت. `BundleItem` برای پکیج. `ProductImage` (حداقل یک تصویر پیش‌فرض). `ProductTag` (حداکثر 20 تگ، ۲-۶۴ کاراکتر). `RelatedProduct` (Similar/Complementary/CrossSell/UpSell، حداکثر 24). `DiscountPolicy` (General/Campaign/Seasonal، Percentage/FixedAmount، stackable/non-stackable).

**نکات مهم**:
- قیمت برای Gram ذخیره به صورت PricePerGram (PricePerKilogram / 1000).
- WeightQuantity واحد کانوینیکال Grams است.
- پاسخ عمومی قیمت "تومان" و پاسخ ادمین "USD" (تناقضone currency).
- `CatalogProductSnapshot` در `Shared/Contracts` برای خواندن سریع محصول در Cart/Orders.

#### ۴.۴.2 انبار (Inventory)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateStockLocation | `...Features/Locations/Commands/CreateStockLocation/...` | محل نگهداری (فروشخانه/منزل/انبار) |
| CreateSupplier | `...Features/Suppliers/Commands/CreateSupplier/...` | تأمین‌کننده (بانکدار/تولیدکننده/توزیع‌کننده) |
| CreatePurchaseReceipt | `...Features/Purchasing/Commands/CreatePurchaseReceipt/...` | رسید خرید (Draft/Received/Cancelled) |
| AddPurchaseReceiptLine | `...Commands/AddPurchaseReceiptLine/...` | سطر رسید (محصول، quantity، unitCost، currency ISO4217) |
| ReceivePurchaseReceipt | `...Commands/ReceivePurchaseReceipt/...` | تأیید رسید و ایجاد رویداد PurchaseReceiptReceived |
| GetStockBalances | `...Features/Stock/Queries/GetStockBalances/...` | موجودی انبار |
| GetStockLedger | `...Features/Stock/Queries/GetStockLedger/...` | دفتر حقوق انبار (StockLedgerEntry) |

**مدل انبار**: `StockLedgerEntry` immutable با signedQuantity (مثبت=ورودی، منفی=خروجی)، `StockMovementKind` (PurchaseReceipt, RetailSale, TransferOut, TransferIn, Adjustment). `InventoryQuantity` (base unit: piece یا gram). `Money` (ISO4217 3 کاراکتر، 4 رقم اعشار).

**نکات مهم**:
- **بدون رزرو موجودی** در زمان سفارش.
- **بدون نقطه سفارش / حداقل موجودی**.
- `StockMovementKind.RetailSale` تعریف شده اما هیچ workflow فروش حضوری برای ثبت آن وجود ندارد.

#### ۴.۴.3 سفارش (Orders)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateOrder | `...Features/Orders/Commands/CreateOrder/CreateOrderEndpoint.cs` | POST `/api/orders`، سطر سفارش از `CatalogProductSnapshot` (price snapshot)، Confirm اختیاری |
| ChangeOrderStatus | `...Commands/ChangeOrderStatus/...` | تغییر وضعیت (Draft→Confirmed→Processing→Shipped→Delivered/Cancelled) |
| GetOrders | `...Queries/GetOrders/...` | لیست سفارش‌ها |

**مدل سفارش**: `Order` با `OrderStatus {Draft, Confirmed, Processing, Shipped, Delivered, Cancelled}`. `OrderLine` (ProductId, ProductName, UnitPrice, Quantity, DiscountPercent). `Total = Sum(Lines.Total) + ShippingFee`. `OrderLine.Total = UnitPrice * Quantity * (1 - DiscountPercent/100)`.

**نکات مهم**:
- **بدون بررسی موجودی** در زمان CreateOrder.
- **بدون تراکنش پرداخت** در زمان CreateOrder (PaymentChannelId اختیاری، بدون Validate پرداخت).
- Quantity در OrderLine از نوع `decimal` است.
- Transition وضعیت 강制ی شده در Domain (InvalidOperationException در Transition نامعتبر).
- CustomerIdnullable (سفارش میهمان یا کاربر ثبت‌شده).
- Shipping Fee ذخیره می‌شود اما متد Prosedure محاسبه Shipping در Orders نیست ( Shipping Service جداگانه).

#### ۴.۴.4 سبد خرید (Cart)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| AddCartItem | `...Features/Cart/Commands/AddCartItem/...` | POST `/api/cart/items` (AllowAnonymous، نیاز به هدر X-Cart-Id) |
| SetCartItemQuantity | `...Commands/SetCartItemQuantity/...` | PUT مقدار |
| RemoveCartItem | `...Commands/RemoveCartItem/...` | DELETE سطر |
| GetCart | `...Queries/GetCart/...` | GET `/api/cart` |

**مدل سبد**: `Cart` با `Currency = "USD"` (hardcoded). `CartLine` (ProductId, ProductName, UnitPrice, Quantity:int, ByWeight, Min/Max/Increment, DiscountPercent). `CartLine.Total = UnitPrice * Quantity * (1 - Discount/100)`. Concurrency با `409 Conflict`.

**نکته مهم**: `Quantity` از نوع `int` است → **وزن کسرانی (مثلاً 250.5 گرم) در سبد پشتیبانی نمی‌شود**.

#### ۴.۴.5 پرداخت (Payments)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreatePaymentChannel | `...Features/Channels/Commands/CreatePaymentChannel/...` | POST `/api/payments/channels` |
| GetPaymentChannels | `...Queries/...` | لیست کانال‌ها |

**مدل پرداخت**: `PaymentChannel` با `PaymentChannelKind { OnlineGateway=1, PosCash=2, PosWelfare=3 }`. دارد `Provider`, `TerminalName`, `AccountingAccountId`.

**نکته بسیار مهم**: **Transaction پرداخت وجود ندارد**. نه Process، نه Callback، نه Transaction، نه Idempotency، نه استرداد. Order تنها `PaymentChannelId` را نگه می‌دارد.

#### ۴.۴.6 carriesها و إرسال (Shipping)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Shipping CRUD | `Services/Shipping/Shipping/Features/{Methods,Zones,DeliverySlots}` |GET/POST/PUT/DELETE روش، منطقه، بازه |
| ShippingQuote | `.../quote` | POST محاسبه هزینه ارسال (BaseFee یا 0 اگر FreeOverAmount) |

**مدل ارسال**: `ShippingMethod` (DeliveryType: Courier/Post/Pickup, BaseFee, FreeOverAmount, EstimatedDays). `ShippingZone` (Province, City). `DeliverySlot` (DayOfWeek, StartTime, EndTime, Capacity).

#### ۴.۴.7 حسابداری (Accounting)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateAccount | `...Features/Accounts/Commands/CreateAccount/...` | حساب (کد، نام، نوع، والد) |
| CreateJournalEntry | `...Features/Journals/Commands/CreateJournalEntry/...` | سند دوطرفه (Debit/Credit، Validate تساوی در Post) |
| GetTrialBalance | `...Queries/GetTrialBalance/...` | تراز آزمایشی |

**مدل حسابداری**: `Account` (Code, Name, Type, ParentId - hiérarchique). `JournalEntry` (DateOnly, Description, Status: Draft/Posted). `JournalLine` (AccountId, Debit, Credit). `JournalEntry.Post()` validate Debit == Credit.

**نکته مهم**: لینک سفارش→سند حسابداری وجود ندارد. فاکتور فروش وجود ندارد. bottlesnack.

#### ۴.۴.8 هویت (Identity)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Register | `AuthEndpoints.cs` | POST `/api/auth/register` (Customer) |
| Login | `LoginAsync` | POST `/api/auth/login` (JWT+Refresh) |
| LoginBackOffice | `LoginBackOfficeAsync` | POST `/api/auth/login/backoffice` (باید نقش BackOffice/Admin داشته باشد) |
| OTP Request/Verify | `RequestOtpAsync`, `VerifyOtpAsync` | OTP 6 رقمی، 5 دقیقه، حداکثر 5 تلاش (در Development کد نمایش داده می‌شود) |
| Refresh | `RefreshAsync` | Refresh Token چرخشی |
| Me/Profile | `/api/auth/me`, `/api/auth/me` (PUT) | پروفایل کاربر |

**مدل کاربر**: `ApplicationUser : IdentityUser<Guid>` با `DisplayName`, `IsActive`. نقش‌ها: Customer, BackOffice, Admin. Policyها: BackOffice (Admin/BackOffice), Customer, CustomerOrBackOffice, AdminOnly.

**نکات امنیتی**:
- JWT Signing Key Development در کد hardcoded است (`development-only-signing-key-not-for-production`) — در Production باید secret خارجی باشد.
- OTP challenges در `ConcurrentDictionary` در حافظه (in-memory) — در Restart از بین می‌رود.
- Refresh Token hash شده (SHA256) در دیتابیس ذخیره می‌شود.
- Access Token 15 دقیقه، Refresh 14 روز.

#### ۴.۴.9 محتوای (Content)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Create/Update Page | `...Features/Pages/Commands/CreatePage/...` | صفحه با ContentKind (Page/Blog/News/Magazine)، Slug، SEO، Placement |
| ChangePageStatus | `...Commands/ChangePageStatus/...` | Draft/Published/Archived |
| GetPage/GetPlacement | `...Queries/...` | خواندن صفحه بر اساس slug یا placement |

**مدل محتوا**: `ContentPage` با `Title, Slug, Body, Summary, CoverImageUrl, SeoTitle, SeoDescription, Placement, ProductId, IsFeatured, SortOrder, Status, PublishedAt, CreatedAt, UpdatedAt`. حداکثر Body 1,000,000 کاراکتر.

#### ۴.۴.10 تبلیغات (Advertising)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Campaign CRUD | `...Features/AdvertisingEndpoints.cs` | کمپین با Placement (Home/Product/ContentPage)، تاریخ شروع/پایان، اولویت، حداکثر نمایش/کلیک |
| Track Impression/Click | `.../impression`, `.../click` | شمارش نمایش و کلیک |
| AdvertisingPolicy | Singleton | Enabled, RequireDisclosure, MaxAdsPerPlacement (۳)، DefaultDurationDays (۳۰)، FrequencyCapHours (۲۴) |

#### ۴.۴.11 تنظیمات سایت (SiteSettings)
singleton `SiteSetting` با `Id = 00000000-...-0001`. شامل نام سایت، لوگو، متا، شبکه‌های اجتماعی، تلفن پشتیبانی، آدرس، اسکریپت‌های head/body، حالت نگهداری.

#### ۴.۴.12 تعامل (Engagement)
- `CustomerFavorite`: علاقه‌مندی کاربر به محصول.
- `ProductComment`: نظر کاربر بر محصول با `IsApproved` (Moderation).

### ۴.۵ قراردادهای API
تمام Endpointها Minimal API هستند. نمونه‌های مهم:

| Endpoint | Method | Authorization | توضیح |
|---|---|---|---|
| `/api/catalog/products` | GET | Anonymous | لیست محصولات منتشرشده |
| `/api/catalog/products/{id}` | GET | Anonymous | جزئیات محصول |
| `/api/catalog/products` | POST | BackOffice | ایجاد محصول |
| `/api/cart` | GET | Anonymous | سبد خرید (به هدر X-Cart-Id نیاز دارد) |
| `/api/cart/items` | POST | Anonymous | افزودن به سبد |
| `/api/orders` | POST | Optional Auth | ایجاد سفارش |
| `/api/orders/{id}` | — | — | (فقط ChangeStatus وجود دارد) |
| `/api/payments/channels` | GET/POST | BackOffice | مدیریت کانال پرداخت |
| `/api/shipping/methods` | GET | Anonymous | روش‌های ارسال |
| `/api/shipping/quote` | POST | Anonymous | قیمت ارسال |
| `/api/auth/register/login/otp/refresh/me` | POST/GET | Auth | احراز هویت |
| `/api/content/pages` | GET | Anonymous | صفحات CMS |
| `/api/advertising/placements/{placement}` | GET | Anonymous | بنرهای تبلیغاتی |
| `/api/accounting/*` | — | BackOffice | حساب و سند |

**تناقض currency**: پاسخ public Catalog `"تومان"`، پاسخ admin Catalog `"USD"`، پاسخ Cart `"USD"` (hardcoded). پاسخ OrderReceipt `"USD"`.

### ۴.۶ وضعیت رابط کاربری (UI)

#### WebApp (فروشگاه مشتری)
صفحات: Home, Browse, Categories, CategoryProducts, ProductDetails, Cart, Checkout, Orders, Wishlist, Compare, ContentPage, Account, Login, NotFound.
- cart از `DemoStoreApiClient` در Development استفاده می‌شود (in-memory، سفارش در demo رد می‌شود).
- checkout به `DemoStoreApiClient` متصل است که `PlaceOrderAsync` excepción می‌زند ("Orders cannot be placed in demonstration mode").
- Auth با `SessionAuthenticationStateProvider` و JWT.
- Localization fa-IR/en، RTL.

#### BackOffice (پنل مدیریت)
صفحات: Dashboard, Products, Orders, Customers, Inventory, Reports, Settings, Advertising, Content, Components, Accounting, Shipping.
- **BackOfficeDemoStore** است (in-memory، در reload پاک می‌شود، API واقعی نشده است).
- صفحهٔ Products به `CatalogApiClient` واقعی متصل است.
- صفحهٔ Inventory به `InventoryApiClient` واقعی متصل است.
- صفحهٔ Orders به `OrdersApiClient` واقعی متصل است.
- صفحهٔ Accounting به `AccountingApiClient` واقعی متصل است.

### ۴.۷ مدل داده (استخراج‌شده از Migrationها)
هر سرویس دیتابیس جداگانه SQL Server دارد. Schemaها:

**Catalog**: Products, ProductImages, ProductBundleItems, ProductPriceHistory, ProductDiscountPolicies, ProductQuantityDiscountTiers, ProductTags, RelatedProducts, Categories.
**Inventory**: StockLocations, Suppliers, PurchaseReceipts, PurchaseReceiptLines, StockLedgerEntries.
**Accounting**: Accounts, JournalEntries, JournalLines.
**Orders**: Orders, OrderLines.
**Payments**: PaymentChannels.
**Cart**: Carts, CartLines.
**Identity**: AspNetUsers, AspNetRoles, AspNetUserRoles, RefreshTokens.
**Engagement**: CustomerFavorites, ProductComments.
**Content**: ContentPages.
**Advertising**: Campaigns, AdvertisingPolicies.
**Shipping**: ShippingMethods, ShippingZones, DeliverySlots.
**SiteSettings**: SiteSettings.

دقت اعشاری: قیمت 18,4 (Catalog) و 18,2 (Orders/Accounting). Quantity 18,4.

### ۴.۸ یکپارچه‌سازی‌ها
- دیتابیس SQL Server (Internal)
- Identity JWT (Internal)
- Payment Gateway: تعریف نشده (فقط PaymentChannel)
- SMS: تعریف نشده (OTP in-memory)
- Shipping Carrier: تعریف نشده (فقط ShippingMethod داخلی)
- ERP/Accounting External: تعریف نشده (فاکتور غایب)

### ۴.۹ زیرساخت‌های موجود
- Serilog (Console) در API.
- Swagger/OpenAPI در Development.
- EF Core Migrations (per service).
- LocalDB در Development، Remote SQL Server (`185.88.152.22`) در Development برای Catalog.
- CORS policy "WebApp" برای پورت‌های localhost مشخص.
- ExceptionHandler مركزی (`ApiExceptionHandler`).

### ۴.۱۰ نقاط نامشخص (Unverified)
1. آیا Migrationهای همه سرویس‌ها در Production اجرا شده‌اند؟
2.�یا Payment Gateway واقعی integrate شده است؟
3. آیا سرویس SMS برای OTP در Production در نظر گرفته شده است؟
4. آیا BackOfficeDemoStore در Production استفاده می‌شود یا فقط Development؟
5. آیا политика رزرو موجودی تعریف شده است؟

---

## فصل ۵: نقش‌ها و بازیگران

| نقش | توضیح | مجوز/Policy | وضعیت |
|---|---|---|---|
| مشتری (Customer) | ثبت‌نام، ورود، جستجو، سبد، سفارش، نظر، علاقه‌مندی | `Customer` (Authenticated) | Implemented |
| فروشنده/عملیاتی (BackOffice) | مدیریت کالا، سفارش، انبار، حسابداری، تبلیغات، محتوا، تنظیمات | `BackOffice` (Admin/BackOffice) | Implemented |
| مدیر سیستم (Admin) | مدیریت کاربرها، نقش‌ها، تنظیمات حساس | `AdminOnly` | Implemented |
| کارکنان انبار | ثبت رسید، اصلاح موجودی، شمارهрование انبار | `BackOffice` (پیشنهادی) | Proposed |
| کاربران مالی | ثبت سند، تراز آزمایشی، حساب | `BackOffice` (پیشنهادی) | Proposed |
| تأمین‌کننده | ثبت فاکتور خرید، درخواست پرداخت | ندارد | Missing |
| مشتری مهمان (Guest) | جستجو، سبد، سفارش بدون ثبت‌نام | Anonymous / Optional | Implemented (CustomerId nullable) |
| سرویس پرداخت External | Callback درگاه، استعلام وضعیت | ندارد | Missing |
| شرکت حمل‌ونقل | مرسوله، رهگیری، تحویل | ندارد | Missing |
| SMS Provider | ارسال OTP و اعلان | ندارد | Missing |

**نقش‌های تأییدنشده (Proposed)**: کارکنان انبار، کاربران مالی،つニア магазин (POS operator).

---

---

## فصل ۶: فرایندهای کسب‌وکار

در این فصل، هر procession اصلی از ابتدا تا پایان مدل‌سازی شده است. بازیگران، پیش‌شرط، جریان اصلی، مسیرهای جایگزین، خطاها، تغییر وضعیت، تغییر داده، آثار مالی و رویدادهای مرتبط مشخص شده‌اند.

### ۶.۱ ایجاد و انتشار محصول
- **بازیگر**: BackOffice (مدیر کالا)
- **پیش‌شرط**: کاربر دارای نقش BackOffice/Admin؛ دسته‌بندی موجود (اختیاری)
- **جریان اصلی**:
  1. BackOffice فرم ایجاد محصول را پر می‌کند (نام، توضیح، واحد فروش، قیمت، حداقل، گام، دسته).
  2. API `POST /api/catalog/products` صدا زده می‌شود.
  3. `CreateProductHandler` محصول را با `ProductStatus.Draft` ایجاد می‌کند.
  4. رویداد `ProductCreatedDomainEvent` منتشر می‌شود.
  5. پاسخ `201 Created` با شناسه محصول بازمی‌گردد.
- **مسیر جایگزین**: اگر SalesUnitBundle است، آیتم‌های پکیج هم باید ثبت شوند.
- **خطا**: فروش واحد نامعتبر → 400؛ دسته نامعتبر → 400؛ قیمت منفی → 400.
- **تغییر وضعیت**: Draft → (Publish) → Published.
- **آثار مالی**: هیچ (فقط ثبت کالا در کاتالوگ).

### ۶.۲ تعریف قیمت و واحد فروش
- **پیش‌شرط**: محصول در وضعیت Draft یا Published (Editabler).
- **جریان اصلی**:
  1. BackOffice قیمت و واحد فروش (گرم/عدد/بسته/پکیج) را تعیین می‌کند.
  2. `ChangeProductPrice` قیمت جدید را ثبت کرده و سطر قبلی در `ProductPriceHistory` را بسته (Close) و سطر جدید اضافه می‌کند.
  3. `ChangeDiscountTiers` tiers تخفیف را به‌روزرسانی می‌کند.
- **قاعده**: قیمت برای Gram به صورت PricePerGram (PricePerKilogram / 1000) ذخیره می‌شود.
- **نکته**: تاریخچه تغییر قیمت با عامل تغییر (Reason) ثبت می‌شود.

### ۶.۳ ورود کالا به انبار (رسید خرید)
- **بازیگر**: اپراتور انبار / torsh購
- **پیش‌شرط**: محل نگهداری (StockLocation) و تأمین‌کننده (Supplier) موجود باشند.
- **جریان اصلی**:
  1. رسید خرید (PurchaseReceipt) در وضعیت Draft ایجاد می‌شود.
  2. سطرهای رسید اضافه می‌شوند (محصول، مقدار، هزینه واحد، ارز ISO4217).
  3. رسید دریافت (Receive) می‌شود → وضعیت Received.
  4. رویداد `PurchaseReceiptReceivedDomainEvent` منتشر می‌شود.
  5. سطرهای StockLedgerEntry با Quantity مثبت (Inbound) ثبت می‌شوند.
- **خطا**: رسید بدون سطر → 400؛ زمان دریافت قبل از زمان خرید → 400.
- **تغییر موجودی**: StockLedgerEntry ثبت می‌شود، موجودی فیزیکی افزایش می‌یابد.
- **آثار مالی**: هزینه خرید (UnitCost * Quantity) در سطر رسید ثبت می‌شود، اما سند حسابداری خودکار ایجاد نمی‌شود.

### ۶.۴ ثبت و ویرایش سبد خرید
- **بازیگر**: مشتری (Authenticated یا Anonymous با X-Cart-Id)
- **پیش‌شرط**: محصول منتشرشده باشد.
- **جریان اصلی**:
  1. مشتری محصول و مقدار را انتخاب می‌کند.
  2. API `POST /api/cart/items` با هدر X-Cart-Id صدا زده می‌شود.
  3. `CatalogProductSnapshot` از Catalog خوانده می‌شود (قیمت، Min/Max/Increment, ByWeight).
  4. سبد در دیتابیس Cart بارگذاری/ایجاد شده و خط اضافه/به‌روزرسانی می‌شود.
  5. `SaveChangesAsync` و پاسخ CartSnapshot (مجموع، تخفیف، هزینه ارسال=0).
- **اعتبار سنجی**: Quantity باید بین Min و Max باشد و با Increment هم‌خوانی داشته باشد.
- **خطا**: محصول پیدا نشد → 404؛ مقدار نامعتبر → 400؛ هم‌زمانی (Concurrency) → 409.
- **تغییر داده**: سطر CartLine ایجاد/به‌روزرسانی می‌شود.
- **آثار مالی**: هیچ (سبد فقط預存 است، فاکتور ایجاد نمی‌شود).

### ۶.۵ ثبت سفارش آنلاین
- **بازیگر**: مشتری (Authenticated یا مهمان)
- **پیش‌شرط**: سبد خرید خالی نباشد؛ PaymentChannelId در صورت Confirm=true الزامی است.
- **جریان اصلی**:
  1. `CreateOrderHandler` از ClaimTypes.NameIdentifierCustomerId را استخراج می‌کند (یا null برای مهمان).
  2. هر سطر سبد از `IProductSnapshotReader` (Catalog snapshot) خوانده می‌شود.
  3. تخفیف Tier بر اساس Quantity محاسبه شده و سطر OrderLine ایجاد می‌شود.
  4. سفارش در وضعیت Draft ایجاد می‌شود؛ اگر `Confirm=true`، وضعیت Confirmed شده و PaymentChannelId تنظیم می‌شود.
  5. پاسخ `201 Created` با OrderId, Total, ShippingFee.
- **نکته بسیار مهم**: **بررسی موجودی در این مرحله انجام نمی‌شود** (no inventory reservation).
- **نکته بسیار مهم**: **تایید پرداخت در این مرحله انجام نمی‌شود** (PaymentChannel فقط ثبت می‌شود، Transaction غایب است).
- **تغییر وضعیت**: Draft → (Confirm) → Confirmed.
- **آثار مالی**: هیچ (سند حسابداری ایجاد نمی‌شود).

### ۶.۶ پرداخت موفق
- **بازیگر**: مشتری + درگاه پرداخت
- **وضعیت فعلی**: **نا-defined** (Transaction پرداخت وجود ندارد).
- **جریان پیشنهادی (To-Be)**:
  1. مشتری به درگاه پرداخت هدایت می‌شود.
  2. درگاه Callback را ارسال می‌کند.
  3. سرور تراکنش را تأیید می‌کند و سفارش را Confirmed/Paid می‌کند.
  4. موجودی رزرو شده از انبار کاسته می‌شود.
- **شکاف**: PaymentTransaction، PaymentTransactionStatus، Idempotency Key، لینک Order→Transaction غایب است.

### ۶.۷ پرداخت ناموفق و بازیابی عملیات
- **وضعیت فعلی**: غایب (بدون Transaction).
- **جریان پیشنهادی (To-Be)**:
  1. پرداخت ناموفق → سفارش در وضعیت Draft باقی می‌ماند یا Cancelled می‌شود.
  2. موجودی رزرو شده (اگر وجود داشته باشد) آزاد می‌شود.
  3. مشتری می‌تواند سبد را ویرایش و پرداخت مجدد کند.

### ۶.۸ دریافت Callback تکراری درگاه (Idempotency)
- **وضعیت فعلی**: غایب (بدون Transaction، بدون Idempotency).
- **ریسک**: دفعات تکراری Callback می‌تواند مبلغ را دفعات دیگر قابل toegevoegd کند.

### ۶.۹ رزرو و آزادسازی موجودی
- **وضعیت فعلی**: غایب (بدون Reservation).
- **جریان پیشنهادی (To-Be)**:
  1. پس از پرداخت موفق، موجودی قابل فروش (Sellable) کاهش می‌یابد.
  2. در صورت لغو سفارش، موجودی آزاد می‌شود.
  3. StockMovementKind.RetailSale یا StockMovementKind.SaleOutRegister می‌شود.

### ۶.۱۰ برداشت کالا و بسته‌بندی (Pick & Pack)
- **وضعیت فعلی**: غایب (بدون workflow بسته‌بندی و وزن واقعی).
- **جریان پیشنهادی (To-Be)**:
  1. اپراتور انبار اقلام سفارش را جمع‌آوری می‌کند.
  2. وزن واقعی در ترازو ثبت می‌شود.
  3. تفاوت وزن درخواستی و وزن واقعی محاسبه می‌شود.
  4. اگر اختلاف در حد تحمل باشد، سفارش بسته‌بندی شده و می فرستد.
  5. اگر اختلاف بیشتر باشد، تأیید مشتری یا بازپرداخت مابه‌التفاوت نیاز است.

### ۶.۱۱ ارسال سفارش
- **بازیگر**: اپراتور ارسال / شرکت حمل
- **جریان فعلی**:
  1. Order.Status از Shipped به Delivered تغییر می‌کند (ChangeOrderStatus).
  2. ShippingMethodId, ShippingZoneId, DeliverySlotId, ShippingFee در Order ذخیره شده است.
- **نکته**: مرسوله (Shipment) به عنوان Entity جداگانه وجود ندارد. Track ID وجود ندارد.

### ۶.۱۲ تحویل موفق / ناموفق
- **وضعیت فعلی**: فقط OrderStatus.Delivered وجود دارد. 승낙 تحویل، خطای تحویل، برگشت به مبدأ غایب است.

### ۶.۱۳ لغو سفارش
- **جریان فعلی**: OrderStatus.Cancelled فقط از Confirmed یا Processing مجاز است (ChangeOrderStatus).
- **نکته**: موجودی رزرو شده (اگر وجود داشته باشد) آزاد نمی‌شود چون Reservation وجود ندارد.

### ۶.۱۴ مرجوعی کامل و جزئی / استرداد وجه
- **وضعیت فعلی**: **کاملاً غایب**. هیچ Return, Refund, CreditMemo وجود ندارد.

### ۶.۱۵ فروش حضوری و ثبت خروج کالا
- **وضعیت فعلی**: StockMovementKind.RetailSale تعریف شده است، اما UI/Workflow فروش حضوری (POS) وجود ندارد.

### ۶.۱۶ ثبت فاکتور و آثار مالی فروش
- **وضعیت فعلی**: Accounting doublet-entry وجود دارد، اما لینک سفارش→فاکتور→سند غایب است.

### ۶.۱۷ اصلاح موجودی و ثبت دلیل
- **جریان فعلی**: StockMovementKind.Adjustment تعریف شده است، اما endpoint/api برای اصلاح موجودی با دلیل در Inventory Features مشاهده نشد (فقط Query موجود). plausible در BackOfficeInventory وجود دارد اما کد backend برای adjust غایب است.

### ۶.۱۸ ثبت و رسیدگی به شکایت
- **وضعیت فعلی**: غایب (بدون Return/Complaint Entity).

### ۶.۱۹ ویرایش محتوای CMS و انتشار
- **جریان فعلی**:
  1. BackOffice صفحه محتوای Create/Update می‌کند.
  2. وضعیت Draft به DEFAULT.
  3. Publish → Status.Published و PublishedAt ثبت می‌شود.
  4. Query عمومی `/api/content/pages` فقط Published را برمی‌گرداند.

### ۶.۲۰ تغییر نقش یا دسترسی کاربر
- **جریان فعلی**: در Identity، کاربر با نقش Customer ثبت می‌شود. تغییر نقش از طریق API کاربران وجود ندارد (فقط لیست کاربران `/api/users`).

### ۶.۲۱ قطعی سرویس خارجی (پیامک / درگاه / حمل)
- **وضعیت فعلی**: هیچ Retry / Circuit Breaker / Fallback تعریف نشده است.

### ۶.۲۲ بازیابی اطلاعات پس از خطای سیستمی
- **وضعیت فعلی**: استراتژی بک‌آپ و بازیابی تعریف نشده است.

---

## فصل ۷: نیازمندی‌های Functional (FR)

هر نیازمندی با شناسه، عنوان، بیان، هدف، منبع، بازیگر، پیش‌شرط، جریان اصلی، جایگزین، خطا، قواعد، ورودی/خروجی، اولویت، وضعیت فعلی، شواهد، وابستگی، معیار پذیرش و پرسش‌های باز تعریف شده است.

### ۷.1 کاتالوگ محصولات (FR-CAT)

**FR-CAT-001 | ایجاد محصول**
- **بیان**: سیستم باید اجازه دهد کاربر با نقش BackOffice یک محصول جدید با نام، توضیح، واحد فروش، قیمت پایه، حداقل سفارش، گام افزایش و دسته‌بندی ایجاد کند.
- **هدف**:سامАНسازی کالاهای قابل فروش در kataloگ.
- **منبع**: کد `CreateProductHandler.cs`، `CreateProductEndpoint.cs`.
- **بازیگر**: BackOffice/Admin.
- **پیش‌شرط**: احراز هویت و نقش BackOffice.
- **جریان اصلی**: درخواست POST → Validate → Product.Create → SaveChanges → 201.
- **خطا**: SalesUnit نامعتبر → 400؛ قیمت ≤ 0 → 400.
- **قواعد**: نام ۱-۲۰۰ کاراکتر، توضیح ۱-۴۰۰۰ کاراکتر، قیمت > ۰.
- **وضعیت**: Implemented.
- **شواهد**: `Services/Catalog/Catalog/Features/Products/Commands/CreateProduct/`.
- **اولویت**: Must Have.
- **معیار**: پس از POST، محصول در دیتابیس با وضعیت Draft وجود داشته باشد.

**FR-CAT-002 | فروش وزنی (گرم/کیلوگرم)**
- **بیان**: سیستم باید فروش بر حسب گرم را با قیمت برای هر کیلوگرم، حداقل سفارش (پیش‌فرض ۱۰۰ گرم) و گام افزایش (پیش‌فرض ۱۰۰ گرم) پشتیبانی کند.
- **هدف**: پشتیبانی از مواد غذایی فله‌ای.
- **منبع**: `Product.Create(...)` با `QuantityPricingPolicy.ByWeight`.
- **بازیگر**: BackOffice (تعریف)، مشتری (خرید).
- **جریان اصلی**: تعریف محصول با SalesUnit=Gram → قیمت ke kg → سبد با مقدار گرم → محاسبه قیمت.
- **قواعد**: مقدار باید Min و با Increment هم‌خوانی داشته باشد؛ قیمت = Quantity * PricePerGram.
- **وضعیت**: Implemented (در مدل)، Partially Implemented (در UI Cart Quantity از نوع int است، grams کسرانی پشتیبانی نمی‌شود).
- **شواهد**: `QuantityPricingPolicy.ByWeight`, `CartLine.Quantity` از نوع `int`.
- **اولویت**: Must Have.
- **معیار**: ایجاد محصول وزنی و محاسبه درست قیمت برای مقدار grams.

**FR-CAT-003 | فروش تعدادی (عدد)**
- **بیان**: سیستم باید فروش بر حسب عدد (Piece) با قیمت هر عدد، حداقل ۱ و گام ۱ را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `Product.CreateByPiece`, `SalesUnit.Piece`.

**FR-CAT-004 | فروش بسته‌بندی‌شده (Package)**
- **بیان**: سیستم باید فروش بسته‌بندی‌شده (Package) را با قیمت هر بسته پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `Product.CreatePackaged`, `SalesUnit.Package`.

**FR-CAT-005 | فروش پکیجی (Bundle)**
- **بیان**: سیستم باید محصول پکیجی با جزئیات (BundleItem) و قیمت کل پکیج را پشتیبانی کند.
- **قواعد**: پکیج باید حداقل دارای یک آیتم باشد.
- **وضعیت**: Implemented.
- **منبع**: `Product.CreateBundle`, `BundleItem`.

**FR-CAT-006 | تاریخچه قیمت**
- **بیان**: سیستم باید هر تغییر قیمت محصول را با تاریخ اثرかつ دلیل در PriceHistory ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `ProductPriceHistory`, `Product.ChangePrice`.

**FR-CAT-007 | تخفیف پلکانی (Quantity Discount)**
- **بیان**: سیستم باید tiers تخفیف بر اساس مقدار سفارش را با درصد و حداقل مقدار تعریف کند.
- **قواعد**: درصد ۰-۱۰۰؛ minimumQuantity > ۰.
- **وضعیت**: Implemented.
- **منبع**: `QuantityDiscountTier`, `DiscountPolicy.Apply`.

**FR-CAT-008 | وضعیت محصول (Draft/Published/Archived)**
- **بیان**: سیستم باید وضعیت محصول را مدیریت کند؛ Archived قابل Edit نیست، Archived قابل Publish نیست.
- **وضعیت**: Implemented.
- **منبع**: `ProductStatus`, `Product.Publish`, `Product.Archive`, `EnsureEditable`.

**FR-CAT-009 | دسته‌بندی شجره‌ای**
- **بیان**: سیستم باید دسته‌بندی با والد (ParentId)، slug، آیکون، تصویر و ترتیب نمایش را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `Category`, `CategoryConfiguration`.

**FR-CAT-010 | تصویر محصول**
- **بیان**: سیستم باید چندین تصویر با alt text، ترتیب و تصویر پیش‌فرض را ذخیره کند.
- **وضعیت**: Implemented.
- **منبع**: `ProductImage`, `AddImage`, `SetDefaultImage`.

**FR-CAT-011 | تگ و محصولات مرتبط**
- **بیان**: سیستم باید تگ (حداکثر ۲۰) و محصولات مرتبط (Similar/Complementary/CrossSell/UpSell، حداکثر ۲۴) را ذخیره کند.
- **وضعیت**: Implemented.
- **منبع**: `ProductTag`, `RelatedProduct`.

**FR-CAT-012 | جستجو و فیلتر محصولات**
- **بیان**: سیستم باید جستجو بر اساس نام/توضیح، فیلتر دسته، واحد فروش، وضعیت و صفحه‌بندی را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `GetProductsHandler`, `GetProductsEndpoint`.

**FR-CAT-013 | خواندن لحظه‌ای محصول (Snapshot)**
- **بیان**: سیستم باید برای Cart/Orders عکس trabaj (snapshot) از محصول (قیمت، واحد، tiers) را فراهم کند.
- **وضعیت**: Implemented.
- **منبع**: `CatalogProductSnapshot`, `IProductSnapshotReader`, `CatalogProductSnapshotReader`.

**DEC-CAT-001 (تصمیم باز)**: آیا SKU، بارکد، سری/باتچ و تاریخ انقضا در مدل محصول اضافه شوند؟ (فعلاً غایب است)

### ۷.2 سبد خرید (FR-CRT)

**FR-CRT-001 | افزودن به سبد**
- **بیان**: سیستم باید اجازه دهد مشتری محصول و مقدار را به سبد اضافه کند، با اعتبار سنji Min/Max/Increment.
- **وضعیت**: Implemented.
- **منبع**: `AddCartItemEndpoint`, `Cart.Add`, `CartLine.Set`.
- **محدودیت**: Quantity از نوع `int` است → grams کسرانی پشتیبانی نمی‌شود.
- **اولویت**: Must Have.

**FR-CRT-002 | به‌روزرسانی مقدار سبد**
- **بیان**: سیستم باید تغییر مقدار سطر سبد با اعتبار سنji قوانین محصول را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `SetCartItemQuantityEndpoint`, `Cart.Set`.

**FR-CRT-003 | حذف از سبد**
- **بیان**: سیستم باید حذف سطر از سبد را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `RemoveCartItemEndpoint`, `Cart.Remove`.

**FR-CRT-004 |خواندن سبد**
- **بیان**: سیستم باید محتوای سبد با tổng، تخفیف و هزینه ارسال را برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `GetCartEndpoint`, `CartMapper.Map`.
- **نکته**: `DeliveryFee` در CartMapper همیشه ۰ است.

**FR-CRT-005 | هم‌زمانی سبد (Concurrency)**
- **بیان**: سیستم باید در صورت تغییر هم‌زمان سبد، 409 Conflict برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `CartEndpointSupport.SaveAsync` (DbUpdateConcurrencyException → 409).

**DEC-CRT-001 (تصمیم باز)**: آیا Quantity سبد باید decimal باشد تا grams کسرانی پشتیبانی شود؟ (فعلاً int است)

### ۷.۳ سفارش (FR-ORD)

**FR-ORD-001 | ثبت سفارش آنلاین**
- **بیان**: سیستم باید ثبت سفارش از سبد خرید با قیمت لحظه‌ای (snapshot)، مشتری (ثبت‌شده یا مهمان)، روش پرداخت و ارسال را支持 کند.
- **وضعیت**: Implemented (بدون بررسی موجودی وwithout Trांanza پرداخت).
- **منبع**: `CreateOrderHandler`, `CreateOrderEndpoint`.
- **قواعد**: سفارش باید حداقل یک سطر داشته باشد؛ محصول تکراری در سفارش مجاز نیست؛ DiscountPercent ۰-۱۰۰.
- **نکته**: `Confirm=true` ⇒ PaymentChannelId الزامی است.
- **اولویت**: Must Have.

**FR-ORD-002 | تغییر وضعیت سفارش**
- **بیان**: سیستم باید transitionهای مجاز وضعیت سفارش را اعمال کند: Draft→Confirmed→Processing→Shipped→Delivered; Cancelled از Confirmed/Processing.
- **وضعیت**: Implemented.
- **منبع**: `Order.ChangeStatus`, `ChangeOrderStatusHandler`.
- **اولویت**: Must Have.

**FR-ORD-003 | خواندن سفارش‌ها**
- **بیان**: سیستم باید لیست سفارش‌ها را با فیلتر/status برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `GetOrdersEndpoint`, `GetOrdersHandler`.

**FR-ORD-004 | محاسبه جمع سفارش**
- **بیان**:系統 باید Total = Sum(OrderLine.Total) + ShippingFee را محاسبه کند.
- **وضعیت**: Implemented.
- **منبع**: `Order.Total`, `OrderLine.Total`.

**DEC-ORD-001 (تصمیم باز)**: آیا بررسی موجودی قبل از Confirm سفارش الزامی باشد؟ (فعلاً غایب است)
**DEC-ORD-002 (تصمیم باز)**: آیا تایید پرداخت باید قبل از Confirm سفارش باشد؟ (فعلاً غایب است)

### ۷.۴ پرداخت (FR-PAY)

**FR-PAY-001 | تعریف کانال پرداخت**
- **بیان**: سیستم باید تعریف کانال‌های پرداخت (OnlineGateway, PosCash, PosWelfare) با Provider و TerminalName و حساب حسابداری را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `PaymentChannel`, `CreatePaymentChannelHandler`.
- **اولویت**: Must Have (برای تعریف، نه برای Process).

**FR-PAY-002 | پردازش پرداخت اینترنتی (Transaction)**
- **بیان**: سیستم باید تراکنش پرداخت (مبلغ، وضعیت، شناسه درگاه، زمان) را ثبت و Manage کند.
- **وضعیت**: Missing.
- **منبع**: غایب (فقط PaymentChannel وجود دارد).
- **اولویت**: Must Have.
- **ریسک**: عدم پرداخت واقعی، عدم Idempotency Callback.

**FR-PAY-003 | Callback درگاه و Idempotency**
- **بیان**: سیستم باید Callback تکراری را تشخیص داده و دو بار عملیات را انجام ندهد.
- **وضعیت**: Missing.
- **اولویت**: Must Have.

**FR-PAY-004 | استرداد وجه (Refund)**
- **بیان**: سیستم باید استرداد کامل و جزئی وجه را پشتیبانی کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.

### ۷.۵ انبار (FR-INV)

**FR-INV-001 | مدیریت محل نگهداری**
- **بیان**: سیستم باید محل‌های انبار (StockLocation) با نوع (فروشخانه/منزل/انبار) و آدرس را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `StockLocation`, `CreateStockLocation`.

**FR-INV-002 | تأمین‌کننده**
- **بیان**: سیستم باید تأمین‌کنندگان با نوع (بانکدار/تولیدکننده/توزیع‌کننده) را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `Supplier`.

**FR-INV-003 | رسید خرید**
- **بیان**: سیستم باید رسید خرید با فاکتور، تأمین‌کننده، مقصد و سطرها (محصول، مقدار، هزینه واحد، ارز) را ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `PurchaseReceipt`, `PurchaseReceiptLine`.

**FR-INV-004 | دریافت رسید و ثبت LEFT entered存**
- **بیان**: سیستم باید عند دریافت رسید، سطرهای StockLedgerEntry (Inbound) ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `ReceivePurchaseReceipt`, `PurchaseReceiptReceivedDomainEvent`.

**FR-INV-005 | دفتر حقوق انبار (Stock Ledger)**
- **بیان**: سیستم باید هر ورودی/خروجی انبار را به عنوان سطر Immutable با signedQuantity ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `StockLedgerEntry`, `StockMovementKind`.

**FR-INV-006 | بررسی موجودی در زمان سفارش**
- **بیان**: سیستم باید قبل از Confirm سفارش، موجودی کافی را بررسی کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have.
- **ریسک**: فروش بیش از موجودی (overselling).

**FR-INV-007 | رزرو و آزادسازی موجودی**
- **بیان**: سیستم باید پس از پرداخت موفق، موجودی را رزرو کرده و در صورت لغو، آزاد کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have.

**FR-INV-008 | اصلاح موجودی با دلیل**
- **بیان**: سیستم باید اصلاح موجودی (Adjustment) با ثبت دلیل را پشتیبانی کند.
- **وضعیت**: Partial (StockMovementKind.Adjustment تعریف شده، اما API adjustment غایب است).
- **اولویت**: Should Have.

**DEC-INV-001 (تصمیم باز)**: آیا رزرو موجودی سخت (سختاً قبل از پرداخت) یا نرم (در زمان بسته‌بندی) باشد؟

### ۷.۶ حمل‌ونقل (FR-SHP)

**FR-SHP-001 | تعریف روش ارسال**
- **بیان**: سیستم باید روش‌های ارسال (Courier, Post, Pickup) با هزینه پایه، الحد الأدنى برای ارسال رایگان و روز تخمینی را تعریف کند.
- **وضعیت**: Implemented.
- **منبع**: `ShippingMethod`.

**FR-SHP-002 | منطقه و بازه تحویل**
- **بیان**: سیستم باید منطقه (استان/شهر) و بازه زمانی تحویل (روز، ساعت شروع/پایان، ظرفیت) را تعریف کند.
- **وضعیت**: Implemented.
- **منبع**: `ShippingZone`, `DeliverySlot`.

**FR-SHP-003 | قیمت‌نامه ارسال (Quote)**
- **بیان**: سیستم باید قیمت ارسال را بر اساس مجموع سبد، روش و منطقه محاسبه کند (FreeOverAmount).
- **وضعیت**: Implemented.
- **منبع**: `QuoteAsync`, `/api/shipping/quote`.

**FR-SHP-004 | مرسوله و رهگیری**
- **بیان**: سیستم باید ایجاد مرسوله و شناسه رهگیری را پشتیبانی کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.

### ۷.۷ حسابداری (FR-FIN)

**FR-FIN-001 | Chart of Accounts**
- **بیان**: سیستم باید حساب‌های حسابداری با کد، نام، نوع و dendr (والد) را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `Account`, `AccountType`.

**FR-FIN-002 | سند دوطرفه (Journal Entry)**
- **بیان**: سیستم باید سند容어 معتبر با Debit/Credit و Validate تساوی در زمان Post را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `JournalEntry`, `JournalLine`, `JournalEntry.Post`.

**FR-FIN-003 | تراز آزمایشی (Trial Balance)**
- **بیان**: سیستم باید تراز آزمایشی را گزارش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetTrialBalanceEndpoint`.

**FR-FIN-004 | فاکتور فروش و لینک به سفارش**
- **بیان**: سیستم باید فاکتور فروش ایجاد کرده و به سفارش و سند حسابداری لینک کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have (برای производный حسابداری کامل).

**FR-FIN-005 | محاسبه بهای تمام‌شده (COGS)**
- **بیان**: سیستم باید بهای تمام‌شده کالای فروش‌رفته را بر اساس ridges خرید محاسبه کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.

**DEC-FIN-001 (تصمیم باز)**: آیا سطح حسابداری Operational Report است یا Double Entry GL کامل؟ (فعلاً Journal doublet-entry وجود دارد اما لینک سفارش غایب است)

### ۷.۸ CMS و محتوا (FR-CMS)

**FR-CMS-001 | ایجاد صفحه محتوایی**
- **بیان**: سیستم باید صفحه با slug، عنوان، بدنه، خلاصه، تصویر، SEO Title/Description و placement را ایجاد کند.
- **وضعیت**: Implemented.
- **منبع**: `ContentPage`, `CreatePageHandler`.

**FR-CMS-002 | انتشار/بایگانی صفحه**
- **بیان**: سیستم باید وضعیت صفحه (Draft/Published/Archived) را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `ContentPage.Publish`, `ChangePageStatus`.

**FR-CMS-003 | خواندن صفحه عمومی**
- **بیان**: سیستم باید فقط صفحات Published را به کاربران عمومی نمایش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetPageEndpoint` (AllowAnonymous).

**DEC-CMS-001 (تصمیم باز)**: آیا Renderer Markdown/HTML امن برای Body نیاز است؟ (فعلاً sanitization تعریف نشده است)

### ۷.۹ تبلیغات (FR-ADV)

**FR-ADV-001 | مدیریت کمپین تبلیغاتی**
- **بیان**: سیستم باید کمپین با placement، تاریخ شروع/پایان، اولویت، حداکثر نمایش/کلیک را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `Campaign`.

**FR-ADV-002 | نمایش بنر در placement**
- **بیان**: سیستم باید بنرهای فعال و منقضی‌نشده را در placement (Home/Product/ContentPage) نمایش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetPlacementAsync`.

### ۷.۱۰ تنظیمات سایت (FR-SIT)

**FR-SIT-001 | تنظیمات عمومی سایت**
- **بیان**: سیستم باید نام سایت، لوگو، متا، شبکه‌های اجتماعی، آدرس، تلفن پشتیبانی و حالت نگهداری را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `SiteSetting`.

### ۷.۱۱ هویت و دسترسی (FR-IDN)

**FR-IDN-001 | ثبت‌نام و ورود**
- **بیان**: سیستم باید ثبت‌نام (Email/Password/DisplayName) و ورود با JWT را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `AuthEndpoints` (Register, Login).

**FR-IDN-002 | OTP**
- **بیان**: سیستم باید درخواست و تایید کد یک‌بارمصرف 6 رقمی را پشتیبانی کند (۵ دقیقه، حداکثر ۵ تلاش).
- **وضعیت**: Implemented (Development کد نمایش داده می‌شود؛ Production نیاز به provider SMS دارد).
- **منبع**: `RequestOtpAsync`, `VerifyOtpAsync`.

**FR-IDN-003 | نقش و مجوز**
- **بیان**: سیستم باید نقش‌های Customer/BackOffice/Admin و policyهای مربوطه را داشته باشد.
- **وضعیت**: Implemented.
- **منبع**: `IdentityRegistration` (AddAuthorization).

**FR-IDN-004 | پروفایل و تغییر رمز**
- **بیان**: سیستم باید ویرایش DisplayName و تغییر رمز عبور را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `UpdateProfileAsync`, `ChangePasswordAsync`.

**DEC-IDN-001 (تصمیم باز)**: آیا توکن باید در localStorage persist شود؟ (فعلاً نیست، فقط در حافظه AuthSession)

### ۷.۱۲ تعامل و نظرات (FR-ENG)

**FR-ENG-001 | علاقه‌مندی محصول**
- **بیان**: سیستم باید ذخیره/حذف علاقه‌مندی کاربر به محصول را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `CustomerFavorite`.

**FR-ENG-002 | نظر محصول و تایید**
- **بیان**: سیستم باید ثبت نظر محصول و تایید/رد توسط ادمین را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `ProductComment`, `ProductComment.Moderate`.

### ۷.۱۳ بازیابی و اپراتوری (Operations) — غایب
- **FR-OPS-001 | بک‌آپ و بازیابی**: Missing.
- **FR-OPS-002 | مانیتورینگ و لاگ**: Partial (Serilog Console در API).
- **FR-OPS-003 | Rate Limiting**: Missing (bulk در API تعریف نشده است).

---

## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-CAT-001 | قیمت‌گذاری | قیمت برای فروش وزنی (Gram) به صورت PricePerGram ذخیره می‌شود (PricePerKilogram / 1000). | `QuantityPricingPolicy.ByWeight` | Implemented |
| BR-CAT-002 | قیمت‌گذاری | minimumOrderQuantity و orderIncrement باید > ۰ باشند. | `QuantityPricingPolicy` ctor | Implemented |
| BR-CAT-003 | تخفیف | درصد تخفیف باید ۰-۱۰۰ باشد. | `QuantityDiscountTier` ctor | Implemented |
| BR-CAT-004 | تخفیف | اگر政ـدینه non-stackable فعال باشد، فقط همان اعمال می‌شود. | `Product.CalculatePrice` | Implemented |
| BR-CAT-005 | محصول |bundle باید حداقل یک BundleItem داشته باشد. | `Product.Create` / ctor | Implemented |
| BR-CAT-006 | محصول | تگ حداکثر ۲۰ تعداد و طول ۲-۶۴ کاراکتر. | `Product.AddTag` / `ProductTag.Create` | Implemented |
| BR-CAT-007 | محصول | محصولات مرتبط حداکثر ۲۴ و不能 self-related. | `Product.AddRelatedProduct` | Implemented |
| BR-CAT-008 | وضعیت | Archived قابل Edit نیست؛ Archived قابل Publish نیست. | `Product.EnsureEditable`, `Product.Publish` | Implemented |
| BR-CRT-001 | سبد | Quantity سبد باید بین Min و Max باشد و با Increment هم‌خوانی داشته باشد. | `CartLine.Set` | Implemented |
| BR-CRT-002 | سبد | Currency سبد hardcoded "USD". | `Cart.Currency` | Implemented (تناقض با بازار ایران) |
| BR-ORD-001 | سفارش | سفارش باید حداقل یک سطر داشته باشد. | `Order.Confirm` | Implemented |
| BR-ORD-002 | سفارش | محصول تکراری در یک سفارش مجاز نیست. | `Order.AddLine` | Implemented |
| BR-ORD-003 | سفارش | DiscountPercent باید ۰-۱۰۰ باشد. | `Order.AddLine` | Implemented |
| BR-ORD-004 | سفارش | Transition وضعیت فقط طبق flow مجاز (Draft→Confirmed→Processing→Shipped→Delivered; Cancelled از Confirmed/Processing). | `Order.ChangeStatus` | Implemented |
| BR-ORD-005 | سفارش | Confirm=true ⇒ PaymentChannelId الزامی است. | `CreateOrderValidator` | Implemented |
| BR-INV-001 | انبار | signedQuantity نمی‌تواند ۰ باشد. | `StockLedgerEntry` ctor | Implemented |
| BR-INV-002 | انبار | wszystkie receipt lines باید同じ currency داشته باشند. | `PurchaseReceipt.AddLine` | Implemented |
| BR-INV-003 | انبار | زمان دریافت نمی‌تواند قبل از زمان خرید باشد. | `PurchaseReceipt.Receive` | Implemented |
| BR-ACC-001 | حسابداری | هر سطر سند باید یا Debit داشته باشد یا Credit، نه هر دو و نه هیچ‌کدام. | `JournalEntry.AddLine` | Implemented |
| BR-ACC-002 | حسابداری | در زمان Post، مجموع Debit باید برابر مجموع Credit باشد. | `JournalEntry.Post` | Implemented |
| BR-ACC-003 | حسابداری | سند Post شده قابل تغییر نیست. | `JournalEntry.AddLine` | Implemented |
| BR-PAY-001 | پرداخت | PaymentChannelKind ∈ {OnlineGateway, PosCash, PosWelfare}. | `PaymentChannelKind` | Implemented |
| BR-SHP-001 | ارسال | اگر Subtotal ≥ FreeOverAmount، هزینه ارسال ۰ است. | `QuoteAsync` | Implemented |
| BR-SHP-002 | ارسال | DeliverySlot endTime باید بعد از startTime باشد. | `DeliverySlot.Update` | Implemented |
| BR-IDN-001 | هویت | رمز عبور حداقل ۸ کاراکتر، عدد، حرف بزرگ و غیرالفانومریکی. | `IdentityRegistration` (Password options) | Implemented |
| BR-IDN-002 | هویت | OTP ۶ رقمی، منقضی ۵ دقیقه، حداکثر ۵ تلاش. | `AuthEndpoints` (OtpChallenge) | Implemented |

**قواعد مفقود (Missing Business Rules)**:
- BR-PAY-002:Idempotency Callback پرداخت.
- BR-INV-004: verhindern overselling (بررسی موجودی قبل از Confirm).
- BR-FIN-001:لینک سفارش→فاکتور→سند.
- BR-FIN-002:محاسبه بهای تمام‌شده (FIFO/Weighted Average).
- BR-RET-001:سیاست مرجوعی مواد غذایی (نیازمند بررسی حقوقی).
- BR-CUR-001:واحد پولی رسمی (تومان/ریال) و نرخ تبدیل.

---

## فصل ۹: مدل دامنه و مدل داده (Domain & Data Model)

### ۹.۱ واژه‌نامه دامنه
مشاهده فایل `DOMAIN-GLOSSARY-fa-IR.md`.

### ۹.۲ موجودیت‌های اصلی (Entities & Aggregates)

| موجودیت | سرویس | نوع | هویت | ویژگی‌های اصلی |
|---|---|---|---|---|
| Product | Catalog | AggregateRoot | ProductId (Guid) | Name, Description, PricingPolicy, CategoryId, Status, PriceHistory |
| Category | Catalog | AggregateRoot | CategoryId (Guid) | Name, Slug, Icon, Image, ParentId, IsActive |
| ProductImage | Catalog | Entity | ProductImageId | Url, AltText, DisplayOrder, IsDefault |
| BundleItem | Catalog | Entity | Guid | ProductId, Quantity |
| ProductPriceHistory | Catalog | Entity | ProductPriceHistoryId | SalesUnit, PricePerUnit, EffectiveFrom, EffectiveTo, Reason |
| DiscountPolicy | Catalog | Entity | DiscountPolicyId | Name, Kind, Type, Value, MinQty, StartsAt, EndsAt, Priority, IsStackable |
| QuantityDiscountTier | Catalog | ValueObject | — | MinimumQuantity, Percentage |
| QuantityPricingPolicy | Catalog | ValueObject | — | SalesUnit, PricePerUnit, MinQty, Increment, Tiers |
| WeightQuantity | Catalog | ValueObject | — | Grams |
| StockLedgerEntry | Inventory | Entity | StockLedgerEntryId | ProductId, LocationId, SignedQty, Kind, OccurredAt, Reference |
| StockLocation | Inventory | AggregateRoot | StockLocationId | Name, Kind, Address, IsActive |
| Supplier | Inventory | AggregateRoot | SupplierId | Name, Kind, Phone, Notes, IsActive |
| PurchaseReceipt | Inventory | AggregateRoot | PurchaseReceiptId | SupplierId, LocationId, InvoiceNumber, Status, Lines |
| PurchaseReceiptLine | Inventory | Entity | Guid | ProductId, Quantity, UnitCost (Money) |
| InventoryQuantity | Inventory | ValueObject | — | Value |
| Money | Inventory | ValueObject | — | Amount, Currency (ISO4217) |
| Order | Orders | AggregateRoot | OrderId | CustomerId, CustomerName, Status, PaymentChannelId, Shipping*, Total |
| OrderLine | Orders | Entity | OrderLineId | ProductId, ProductName, UnitPrice, Quantity, DiscountPercent |
| PaymentChannel | Payments | AggregateRoot | PaymentChannelId | Name, Kind, Provider, TerminalName, AccountingAccountId |
| Cart | Cart | AggregateRoot | CartId | Currency="USD", Lines |
| CartLine | Cart | Entity | CartLineId | ProductId, Name, Price, Qty(int), ByWeight, Min/Max/Inc, Discount |
| Account | Accounting | AggregateRoot | AccountId | Code, Name, Type, ParentId, IsActive |
| JournalEntry | Accounting | AggregateRoot | JournalEntryId | Date, Description, Status, Lines |
| JournalLine | Accounting | Entity | JournalLineId | AccountId, Debit, Credit |
| ApplicationUser | Identity | — | Guid | Email, DisplayName, IsActive, Roles |
| ContentPage | Content | AggregateRoot | ContentPageId | Title, Slug, Body, SEO, Placement, Status, PublishedAt |
| Campaign | Advertising | — | Guid | Name, Placement, StartAt, EndAt, Priority, MaxImpressions, MaxClicks |
| ShippingMethod | Shipping | — | Guid | Name, DeliveryType, BaseFee, FreeOverAmount, EstimatedDays |
| ShippingZone | Shipping | — | Guid | Name, Province, City |
| DeliverySlot | Shipping | — | Guid | Name, DayOfWeek, Start, End, Capacity |
| SiteSetting | SiteSettings | Singleton | Guid (fixed) | SiteName, SEO, Social, Maintenance, Scripts |

### ۹.۳ روابط و 하나가یت (Uniqueness)
- Product ← CategoryId (بدون FKreal، منطقی) — **نکته: Comment در کد می‌گوید "deliberately no navigation or database FK coupling"**.
- Product ← ProductImage (1:N, Cascade).
- Product ← BundleItem, PriceHistory, DiscountPolicy, RelatedProduct, Tags (1:N, Cascade).
- StockLedgerEntry ← ProductId, LocationId (بدون FKreal به Catalog/Inventory Cross-service).
- PurchaseReceipt ← SupplierId, DestinationLocationId.
- PurchaseReceiptLine ← PurchaseReceiptId (Cascade).
- Order ← PaymentChannelId (FK به Payments).
- OrderLine ← OrderId (Cascade).
- JournalLine ← JournalEntryId (Cascade).
- Account.Code Unique.
- ProductTag (ProductId, Value) Unique.
- RelatedProduct (ProductId, ProductId, Kind) Unique.

### ۹.۴ چرخه عمر مهم (State Machines)

#### OrderStatus
```
Draft --(Confirm)--> Confirmed --(Process)--> Processing --(Ship)--> Shipped --(Deliver)--> Delivered
   |                    |                      |                      |
   +----(Cancel)--------+----(Cancel)-----------+----------------------+
   (Cancel only from Confirmed/Processing; Delivered/Cancelled are terminal)
```

#### ProductStatus
```
Draft --(Publish)--> Published --(Archive)--> Archived
  ^                                            |
  |--------------------------------------------+ (Archived cannot be Published)
```

#### PurchaseReceiptStatus
```
Draft --(Receive)--> Received
Draft --(Cancel)--> Cancelled
(Received and Cancelled are terminal)
```

#### PublicationStatus (Content)
```
Draft --(Publish)--> Published --(Archive)--> Archived
Draft <--(Unpublish)-- Published
```

#### JournalEntryStatus
```
Draft --(Post)--> Posted
(Posted is terminal for editing)
```

### ۹.۵ قيود داده (Data Constraints)
- قیمت: Precision 18,4 (Catalog), 18,2 (Orders/Accounting).
- Quantity: Precision 18,4 (Inventory/OrderLine), int (CartLine).
- Money: ISO4217 3 کاراکتر، ۴ رقم اعشار، منفی مجاز نیست.
- Product.Name: MaxLength 200.
- Category.Name: MaxLength 160.
- Slug: فقط letter/digit/-/_/، طول ۱-۱۶۰.
- JournalEntry: Debit==Credit در Post.

### ۹.۶ مالکیت داده و مرز تراکنشی
هر سرویس مالک دیتابیس خودش است. **بدون Transaction trسوز Cross-service**. `CatalogProductId` در Inventory/Orders مرجع λοجیکی است بدون Foreign Key واقعی (که Risk dangling reference ایجاد می‌کند).

### ۹.۷ نمودار Conceptual
مشاهده فایل `docs/business/diagrams/product-domain.mmd`.

> محدوده: این فایل فقط دامنه **Catalog** را پوشش می‌دهد. نمودارهای Inventory، Orders و Accounting در فایل‌های دیگر همین پوشه‌اند (`inventory-ledger.mmd`، `order-flow.mmd`، `order-state.mmd`، `accounting-double-entry.mmd`). Cart و Payments هنوز نمودار جداگانه ندارند.

---

## فصل ۱۰: قراردادهای رابط کاربری (UI Contracts)

### ۱۰.۱ صفحات WebApp (Storefront)
| صفحه | نقش مجاز | توضیح | وضعیت |
|---|---|---|---|
| Home | Anonymous | بنر، محصولات پیشنهاده، اسلایدر تبلیغاتی | Implemented |
| Browse | Anonymous | لیست محصولات، جستجو، فیلتر | Implemented |
| Categories | Anonymous | فهرست دسته‌بندی‌ها | Implemented |
| CategoryProducts | Anonymous | محصولات دسته | Implemented |
| ProductDetails | Anonymous | جزئیات محصول، تصویر، قیمت، افزودن به سبد | Implemented |
| Cart | Anonymous/Auth | سبد خرید، تغییر مقدار، حذف | Implemented (DemoStore در Development) |
| Checkout | Auth | نشانی، روش ارسال، بازه، ثبت سفارش | Partial (DemoStore PlaceOrder می‌زند exception) |
| Orders | Auth | تاریخچه سفارش‌ها | Implemented |
| Wishlist | Auth | علاقه‌مندی‌ها | Partial (بدون endpoint耐久 backend) |
| Compare | Anonymous/Auth | مقایسه دو محصول | Implemented |
| ContentPage | Anonymous | صفحات CMS (slug) | Implemented |
| Account | Auth | پروفایل، رمز | Implemented |
| Login | Anonymous | ورود/OTP | Implemented |

### ۱۰.۲ صفحات BackOffice (Admin)
| صفحه | نقش مجاز | توضیح | وضعیت |
|---|---|---|---|
| Dashboard | BackOffice | KPIها، نمودارها | DemoStore (in-memory) |
| Products | BackOffice | CRUD محصول، قیمت، تصویر، تاریخچه | Implemented (API واقعی) |
| Orders | BackOffice | تغییر وضعیت سفارش | Implemented (API واقعی) |
| Customers | BackOffice | لیست کاربران | DemoStore |
| Inventory | BackOffice | محل، تأمین‌کننده، رسید، ledger | Implemented (API واقعی) |
| Reports | BackOffice | گزارش‌ها | DemoStore |
| Settings | BackOffice | تنظیمات سایت | Implemented (API واقعی) |
| Advertising | BackOffice | کمپین، политика | Implemented (API واقعی) |
| Content | BackOffice | صفحات CMS | Implemented (API واقعی) |
| Accounting | BackOffice | حساب، سند، تراز آزمایشی | Implemented (API واقعی) |
| Shipping | BackOffice | روش، منطقه، بازه | Implemented (API واقعی) |
| Components | BackOffice | نمایش گالeria UI | Demo |

### ۱۰.۳ Componentهای UI (Storefront Library)
- **Components/Store**: Cart (CartContents, CartDrawer, CartItem, ShoppingCartSummary), Categories, Checkout (DeliveryLocationSelector, DeliverySlotSelector), Common (PriceDisplay, AdBanner, AdvertisingSlider, ErrorState, LoadingSkeleton, etc.), Navigation, Products.
- **Components/Admin**: 14 کامپوننت مشترک (Shell, Sidebar, TopBar, DataTable, etc.).
- **Components/UI**: ۹۰ primitive (SfButton, SfTextField, SfSelect, SfDialog, etc.).

### ۱۰.۴ اعتبارسنجی UI
- Frontend validation وجود دارد (فیلدهای requerده، Range).
- Backend validation با `ValidationEndpointFilter<TRequest>` و FluentValidation در همه Endpointهای Admin.
- Endpointهای Public (GET محصول، سبد) دارای validatorهای軽 می‌باشند.

### ۱۰.۵ رفتارهای خطا در UI
- `ApiException` برای 400/404/409.
- لایه Loading، Empty، Error در Components مشترک (SfAlert, EmptyState, ErrorState, LoadingSkeleton).
- **نکته**: Retry خودکار پس از 401 وجود ندارد. 토کن در storage persist نمی‌شود.

---

---

## فصل ۱۱: قراردادهای خارجی و API

### ۱۱.۱ APIهای داخلی (Backend)
تمام Endpointها Minimal API در `Presentations/Api` هستند. ساختار کلی:

| گروه API | Endpoint نمونوی | Method | Authorization |
|---|---|---|---|
| Katalog | `/api/catalog/products` | GET | Anonymous |
| Katalog | `/api/catalog/products/{id}` | GET | Anonymous |
| Katalog | `/api/catalog/products` | POST | BackOffice |
| Katalog | `/api/catalog/categories` | GET | Anonymous |
| Katalog | `/api/catalog/categories` | POST | BackOffice |
| Cart | `/api/cart` | GET | Anonymous (هدر X-Cart-Id) |
| Cart | `/api/cart/items` | POST | Anonymous (هدر X-Cart-Id) |
| Cart | `/api/cart/items/{id}` | PUT/DELETE | Anonymous (هدر X-Cart-Id) |
| Orders | `/api/orders` | POST | Optional Auth |
| Orders | `/api/orders/{id}/status` | PUT | Auth (مالک یا BackOffice) |
| Payments | `/api/payments/channels` | GET/POST | BackOffice |
| Shipping | `/api/shipping/methods` | GET | Anonymous |
| Shipping | `/api/shipping/zones` | GET | Anonymous |
| Shipping | `/api/shipping/slots` | GET | Anonymous |
| Shipping | `/api/shipping/quote` | POST | Anonymous |
| Identity | `/api/auth/register` | POST | Anonymous |
| Identity | `/api/auth/login` | POST | Anonymous |
| Identity | `/api/auth/login/backoffice` | POST | Anonymous (نقز BackOffice/Admin) |
| Identity | `/api/auth/otp/request` | POST | Anonymous |
| Identity | `/api/auth/otp/verify` | POST | Anonymous |
| Identity | `/api/auth/refresh` | POST | Anonymous |
| Identity | `/api/auth/me` | GET/PUT | Auth |
| Content | `/api/content/pages` | GET | Anonymous |
| Content | `/api/content/placements/{placement}` | GET | Anonymous |
| Advertising | `/api/advertising/placements/{placement}` | GET | Anonymous |
| Advertising | `/api/advertising/campaigns/{id}/impression` | POST | Anonymous |
| Accounting | `/api/accounting/accounts` | GET/POST | BackOffice |
| Accounting | `/api/accounting/journals` | POST | BackOffice |
| Accounting | `/api/accounting/trial-balance` | GET | BackOffice |
| Inventory | `/api/inventory/locations` | GET/POST | BackOffice |
| Inventory | `/api/inventory/suppliers` | GET/POST | BackOffice |
| Inventory | `/api/inventory/purchase-receipts` | POST | BackOffice |
| Inventory | `/api/inventory/stock-balances` | GET | BackOffice |
| Inventory | `/api/inventory/stock-ledger` | GET | BackOffice |
| SiteSettings | `/api/site-settings` | GET | Anonymous |
| SiteSettings | `/api/admin/site-settings` | GET/PUT | BackOffice/Admin |

### ۱۱.۲ contractهای درخواست و پاسخ
- **CreateProductRequest**: Name, Description, CategoryId, SalesUnit, Price, MinimumQuantity, QuantityIncrement, QuantityDiscounts[], BundleItems[].
- **CreateProductResponse**: ProductId, SalesUnit.Name.
- **CreateOrderRequest**: CustomerName, PaymentChannelId?, Lines[], Confirm?, ShippingMethodId?, ShippingZoneId?, DeliverySlotId?, ShippingFee.
- **CreateOrderResponse**: OrderId, Status, Total, ShippingFee.
- **CartSnapshot**: Items[], Subtotal, DeliveryFee, Discount, Total, Currency.
- **CatalogProductSnapshot**: ProductId, Name, UnitPrice, MinimumQuantity, Increment, MaximumQuantity, ByWeight, DiscountTiers[].

### ۱۱.۳ احراز هویت API
- JWT Bearer (Access Token ۱۵ دقیقه، Signing Key HMAC-SHA256).
- Refresh Token (۱۴ روز، Hash شده SHA256 در دیتابیس).
- politiche: BackOffice, Customer, CustomerOrBackOffice, AdminOnly.
- CORS: policy "WebApp" برای Origins مشخص localhost.

### ۱۱.۴ یکپارچه‌سازی‌های External (غایب / Partial)
| One-서vis | نوع | قرارداد | وضعیت |
|---|---|---|---|
| Payment Gateway | External | درگاه پرداخت ایران (شاپرک/پی‌پال/نام اختصاری) | Missing — فقط تعریف PaymentChannel |
| SMS Provider | External | ارسال OTP و اعلان سفارش | Missing — OTP در Development نمایش داده می‌شود |
| Shipping Carrier | External | مرسوله، رهگیری،تحویل | Missing — فقط ShippingMethod داخلی |
| Accounting ERP | External | 피دانت فاکتور، 피دانت حسابداری | Missing — Journal داخلی وجود دارد، لینک External غایب |
| Identity Provider | External |None (ASP.NET Core Identity داخلی) | Implemented |

### ۱۱.۵ Idempotency و Retry
- **Cart**: Concurrency با `409 Conflict` و retry یکباری در `CartStateService`.
- **Payment**: **غایب** (بدون Transaction، بدون Idempotency Key).
- **Order**: **غایب** (بدون deduplication ثبت سفارش).

### ۱۱.۶ Timeout و Circuit Breaker
- Storefront `HttpClient.Timeout` = ۲۰ ثانیه (StorefrontOptions.TimeoutSeconds).
- **Circuit Breaker**: غایب.
- **Retry**: فقط یکبار Cart Concurrency در `CartStateService`.

---

## فصل ۱۲: نیازمندی‌های غیرعملکردنی (NFR)

هر NFR قابل سنجش است. پارامترهای نامشخص با DEC-… مشخص شده‌اند.

### ۱۲.۱ امنیت (NFR-SEC)

| شناسه | بیان | معیار پذیرش | وضعیت |
|---|---|---|---|
| NFR-SEC-001 | احراز هویت باید JWT باشد با Access Token کوتاه‌مدت. | Access Token ≤ ۱۵ دقیقه؛ Refresh Token hashed در DB. | Implemented |
| NFR-SEC-002 | کلید امضای JWT در Production نمی‌تواند hardcoded باشد. | در Production از Secret Store/Env؛ Development key رد شود. | Partial (Development hardcoded) |
| NFR-SEC-003 | کنترل دسترسی بر اساس نقش (RBAC) برای endpointهای Admin. | [Authorize]("BackOffice") / "AdminOnly" روی تمام commandهای Admin. | Implemented |
| NFR-SEC-004 | جلوگیری از دسترسی سطح شیء (IDOR/BOLA) در سفارشات. | مشتری فقط سفارشات خود را می‌بیند (CustomerId filter). | Implemented |
| NFR-SEC-005 | محافظت از Callback پرداخت (به ویژگی غایب اشاره می‌شود). | — | Missing (Transaction غایب) |
| NFR-SEC-006 | لاگ نباید حاوی اطلاعات حساس (کارت، رمز) باشد. | Serilog Console بدون Mask کردن صریح برای حروف حساس — Needs review. | Unverified |
| NFR-SEC-007 | Rate Limiting برای احراز هویت و OTP. | محدودیت دفعات OTP ۵ تلاش وجود دارد؛ Rate Limiting سطح API غایب است. | Partial |
| NFR-SEC-008 | CORS فقط برای Origins معتبر. | Policy "WebApp" با WithOrigins محدود. | Implemented |
| NFR-SEC-009 | رمز عبور باید پیچیدگی داشته باشد. | ۸ کاراکتر، عدد، بزرگ، غیرالفانومریکی. | Implemented |
| NFR-SEC-010 | Audit Trail برای تغییرات حساس (قیمت، موجودی، وضعیت سفارش). | Domain Event برای CreateProduct/PurchaseReceiptReceived وجود دارد؛ Audit Trail عمومی غایب است. | Partial |

### ۱۲.۲ کارایی (NFR-PERF)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-PERF-001 | پاسخ API جستجوی محصولات. | < ۲ ثانیه برای ۱۰۰۰ محصول (DEC-PERF-001) | Unverified |
| NFR-PERF-002 | بارگذاری سبد خرید. | < ۱ ثانیه | Unverified |
| NFR-PERF-003 | صفحه‌بندی查�هها. | PageSize ≤ ۱۰۰ | Implemented (GetProductsValidator) |

### ۱۲.۳ دسترس‌پذیری (NFR-AVAIL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-AVAIL-001 | دسترس‌پذیری API. | SLA تعریف نشده (DEC-AVAIL-001) | Missing |
| NFR-AVAIL-002 | PWA fallback آفلاین. | Shell cached، responseهای API cache نمی‌شوند. | Implemented (partial) |

### ۱۲.۴ قابلیت اطمینان (NFR-REL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-REL-001 | inconsistency دیتابیس Cross-service. | هر سرویس DB جداگانه؛ بدون Transaction trسوز. | Implemented (معماری) |
| NFR-REL-002 | ذخیره پرداخت ناموفق. | — | Missing |

### ۱۲.۵ مقیاس‌پذیری (NFR-SCAL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-SCAL-001 | تعداد کاربران همزمان. | تعریف نشده (DEC-SCAL-001) | Missing |

### ۱۲.۶ حریم خصوصی (NFR-PRIV)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-PRIV-001 | حذف اطلاعات کاربر (Right to be Forgotten). | — | Missing |
| NFR-PRIV-002 | لاگ بدون PII. | — | Unverified |

### ۱۲.۷ سایر NFRها (Maintainability, Observability, Backup, Deployment, Compatibility, Localization, Data Retention, Disaster Recovery)
تمامی موارد بالا در نسخه فعلی تعریف نشده یا جزئی است:
- **Observability**: Serilog Console فقط در API (NFR-OBS-001: Partial).
- **Backup/Recovery**: تعریف نشده (NFR-BAK-001: Missing).
- **Localization**: fa-IR/en در StorefrontText وجود دارد (NFR-LOC-001: Implemented partial).
- **Accessibility UI**: فوکوس کیبورد حفظ شده، reduced-motion (NFR-ACC-001: Partial).
- **Maintainability**: Vertical Slice و Modular Monolith (NFR-MNT-001: Implemented).

---

## فصل ۱۳: امنیت و انطباق (Security & Compliance)

### ۱۳.۱ کنترل‌های امنیتی موجود
1. JWT Authentication با Issuer/Audience validation.
2. Password complexity (ASP.NET Core Identity).
3. Authorization Policyها (BackOffice, AdminOnly, Customer).
4. CORS policy محدود.
5. OTP با محدودیت ۵ تلاش و ۵ دقیقه انقضا.
6. Refresh Token Hash (SHA256) و Revoke در Refresh.
7. ExceptionHandler مركزی (بدون افشای جزئیات داخلی).
8. ValidationEndpointFilter برای تمام Requestها.

### ۱۳.۲ شکاف‌های امنیتی
| شناسه | دارایی | سناریو | ضعف | پیامد | سطح ریسک |
|---|---|---|---|---|---|
| RISK-SEC-001 | JWT Signing Key | افزایشymsal به کلید Development | hardcoded در کد |ñت acceder توکن | High |
| RISK-SEC-002 | Payment Process |utzغياب Transaction پرداخت | پرداخت جعلی/تکراری |}zède کردن وجه | Critical |
| RISK-SEC-003 | OTP |utzذخیره In-memory | Restart باعث از بین رفتن چالش‌ها |uzənمانع赭леخل OTP | Medium |
| RISK-SEC-004 | Logging |utzلاگ حاوی PII | بررسی نشده |uzənافشای اطلاعات | Unverified |
| RISK-SEC-005 | Rate Limiting |utz brute force login/OTP | немає middleware محدودیت |uzənسuciaپاسورد | Medium |

### ۱۳.۳ الزامات امنیتی پیشنهادی
- NFR-SEC-002 را حل کنید (Production Secret).
- Payment Transaction و Idempotency اضافه شود.
- WAF / Rate Limiting middleware اضافه شود.
- Audit Log برای عملیات حساس.
- Penetration Test قبل از Production.

### ۱۳.۴ مقررات و منابع بررسی‌شده (بازار ایران)
| موضوع | دامنه | منبع | نوع الزام | وضعیت پیاده‌سازی |
|---|---|---|---|---|
| واحد پولی (ریال/تومان) | نمایش مبلغ | — | NEEDS LEGAL REVIEW | Missing (USD hardcoded) |
| فاکتور الکترونیکی | فروش | — | NEEDS LEGAL REVIEW | Missing |
| neomacفروش مواد غذایی | برچسب‌گذاری | — | NEEDS LEGAL REVIEW | Missing |
| neomacحماية اطلاعات شخصی | اطلاعات مشتری | — | NEEDS LEGAL REVIEW | Partial (Identity) |
| neomacتجارت الکترونیک | договор فروش | — | NEEDS LEGAL REVIEW | Missing |

**توجه**: تمام موارد حقوقی/مالیاتی در فصل ۱۷ به عنوان `DEC-LEGAL-*` ثبت شده‌اند و نیازمند راستی‌آزمایی Exterior هستند.

---

## فصل ۱۴: گزارش‌ها و شاخص‌های کسب‌وکار

| گزارش | تعریف | منبع داده | فیلتر | نقش مجاز | وضعیت |
|---|---|---|---|---|---|
| تراز آزمایشی (Trial Balance) | مجموع Debit و Credit به حساب | Accounting.JournalLines | تاریخ، حساب | BackOffice | Implemented |
| فروش روزانه | المجموع سفارشات | Orders.Orders | تاریخ، وضعیت | BackOffice | Partial (فقط Order وجود دارد، گزارش UI Demo است) |
| موجودی انبار | StockLedgerEntry aggregation | Inventory.StockLedgerEntries | محصول، محل | BackOffice | Implemented (Query) |
| оборот کالا | فروش بر اساس محصول | OrderLines | دسته، تاریخ | BackOffice | Missing |
| گزارش تخفیف | استفاده از tiers | Catalog.DiscountPolicy | تاریخ | BackOffice | Missing |
| گزارش trägtواری | Reviewledger | — | — | — | Missing |

---

## فصل ۱۵: شکاف‌ها و نقایص (GAP Analysis)

مشابهه فایل `GAP-ANALYSIS-fa-IR.md`. خلاصه مهم‌ترین شکاف‌ها:

| شناسه شکاف | حوزه | شرح |
|---|---|---|
| GAP-001 | پرداخت | Transaction پرداخت، Callback، Idempotency غایب است. |
| GAP-002 | انبار | رزرو و آزادسازی موجودی، جلوگیری از فروش بیش از موجودی غایب است. |
| GAP-003 | حسابداری | فاکتور فروش، لینک سفارش→فاکتور، بهای تمام‌شده غایب است. |
| GAP-004 | فروش حضوری | POS/workflow فروش حضوری غایب است (فقط StockMovementKind.RetailSale تعریف شده). |
| GAP-005 | وزن واقعی | 워크فلوCompare وزن درخواستی vs واقعی و بازپرداخت اختلاف غایب است. |
| GAP-006 | واحد پولی | Cart.Currency و پاسخ‌ها "USD" در حالی که بازار ایران تومان/ریال است. |
| GAP-007 | پیامک | Provider SMS برای OTP و اعلان غایب است. |
| GAP-008 | مرجوعی | Return/Refund Entity و workflow غایب است. |
| GAP-009 | بک‌آپ/بازیابی | استراتژی بک‌آپ و DRP تعریف نشده است. |
| GAP-010 | Rate Limiting | محدودیت سطح API غایب است. |
| GAP-011 | Audit Trail | لاگ عملیات حساس (قیمت، موجودی، وضعیت) غایب است. |
| GAP-012 |货架ماث | SKU، بارکد، سری/باتچ، تاریخ انقضا غایب است. |

---

## فصل ۱۶: فرضیات، محدودیت‌ها و تصمیم‌های باز

| شناسه | توضیح مسئله | گزینه‌ها | پیامدها | مالک تصمیم | اثر |
|---|---|---|---|---|---|
| DEC-CUR-001 | واحد پولی رسمی (تومان vs ریال) و نرخ تبدیل | تومان، ریال، هر دو | تأثیر بر نمایش مبلغ، فاکتور، حسابداری | صاحب کسب‌وکار + مالیاتی | Crittical |
| DEC-PAY-001 | درگاه پرداخت ایران | شاپرک، pepper، نام اختصاری دیگر | تأثیر بر Integration پیメント | صاحب کسب‌وکار | Critical |
| DEC-INV-001 | política رزرو موجودی | سخت (قبل از پرداخت)، نرم (بسته‌بندی) | تأثیر بر overselling و تجربه مشتری |عملياتی | Critical |
| DEC-FIN-001 | سطح حسابداری | Operational report، Double Entry GL کامل | تأثیر بر فاکتور و sustainability |مالی | Critical |
| DEC-LEGAL-001 | قوانین فروش مواد غذایی | تأیید حقوقی مورد نیاز | تأثیر بر برچسب، مرجوعی، انقضا |حقوقی | High |
| DEC-CRT-001 | Quantity سبد int vs decimal | int (فعلی)، decimal (تأمین grams کسرانی) | تأثیر بر فروش وزنی دقیق |توسعه | High |
| DEC-ORD-001 | بررسی موجودی قبل از Confirm | بله، خیر | جلوگیری از overselling |عملياتی | High |
| DEC-ORD-002 | تایید پرداخت قبل از Confirm | بله، خیر | اطمینان از دریافت وجه |مالی | High |
| DEC-IDN-001 | persist کردن توکن | localStorage، فقط در حافظه | امنیت vs تجربه کاربری |امنیت | Medium |
| DEC-CMS-001 | Renderer Markdown/HTML | امن، نام güven | XSS risk |توسعه | Medium |

---

## فصل ۱۷: اولویت‌بندی و نقشه راه پیشنهاchny

### ۱۷.1 روش MoSCoW

**Must Have**:
- FR-CAT-001 تا FR-CAT-013 (کاتالوگ)
- FR-CRT-001 تا FR-CRT-005 (سبد)
- FR-ORD-001 تا FR-ORD-004 (سفارش)
- FR-PAY-001 (تعریف کانال)
- FR-INV-001 تا FR-INV-005 (انبار پایه)
- FR-SHP-001 تا FR-SHP-003 (ارسال پایه)
- FR-FIN-001 تا FR-FIN-003 (حسابداری پایه)
- FR-IDN-001 تا FR-IDN-004 (هویت)
- FR-CMS-001 تا FR-CMS-003 (CMS)
- FR-ADV-001, FR-ADV-002 (تبلیغات)
- FR-SIT-001 (تنظیمات)
- FR-ENG-001, FR-ENG-002 (تعامل)
- GAP-001 (پرداخت Transaction)، GAP-002 (رزرو موجودی)، GAP-003 (فاکتور)

**Should Have**:
- FR-PAY-002, FR-PAY-003, FR-PAY-004 (پردازش پرداخت، Callback، استرداد)
- FR-INV-006, FR-INV-007 (بررسی و رزرو موجودی)
- FR-FIN-004, FR-FIN-005 (فاکتور، COGS)
- FR-SHP-004 (مرسوله)
- GAP-005 (وزن واقعی)، GAP-006 (واحد پولی)، GAP-008 (مرجوعی)

**Could Have**:
- FR-OPS-001 تا FR-OPS-003 (بک‌آپ، مانیتورینگ، Rate Limiting)
- DEC-CMS-001 (Renderer محتوا)

**Won't Have in Current Scope**:
- فروش حضوری کامل (POS) — برای نسخه ۲
- App Storeهای Native — فقط PWA

### ۱۷.2 نقشه راه (تحزئیاتی، نه قطعی)
1. نسخه α: fixing Currency (تومان/ریال) + Payment Transaction skeleton.
2. نسخه β: Inventory Reservation + Order→Invoice link.
3. نسخه γ: POS + Weight real + Refund.
4. نسخه δ: Backup/DR + Rate Limiting + Audit Trail.

> **توجه**: این نقشه راه پیشنهادی است و نیاز به تأیید صاحب کسب‌وکار دارد.

---

## فصل ۱۸: ماتریس ردیابی (Traceability Matrix)

مشاهده فایل `REQUIREMENTS-TRACEABILITY-fa-IR.md`.

---

## فصل ۱۹: منابع و شواهد

| نوع | مسیر / نام | توضیح |
|---|---|---|
| کد منبع | `Services/Catalog/Catalog/...` | مدل محصول، قیمت، تخفیف، تاریخچه |
| کد منبع | `Services/Inventory/Inventory/...` |导团،ceipt،ledger |
| کد منبع | `Services/Orders/Orders/...` | سفارش، سطر، وضعیت |
| کد منبع | `Services/Payments/Payments/...` | کانال پرداخت (بدون Transaction) |
| کد منبع | `Services/Cart/Cart/...` | سبد، سطر سبد |
| کد منبع | `Services/Accounting/Accounting/...` | حساب، سند، تراز |
| کد منبع | `Services/Identity/Identity/...` | JWT، OTP، نقش |
| کد منبع | `Shared/Shared/Seedwork/...` | Aggregate, Entity, ValueObject, DomainEvent |
| کد منبع | `Shared/Shared/Contracts/CatalogProductSnapshot.cs` | قرارداد سnapshot محصول |
| Migration | `Services/*/Persistence/Migrations/` | Scheme دیتابیس هر سرویس |
| تنظیمات | `Presentations/Api/appsettings.json` | ConnectionStrings، Authentication |
| نمایش | `Presentations/WebApp/Pages/*.razor` | صفحات فروشگاه |
| نمایش | `Presentations/BackOffice/Pages/*.razor` | صفحات مدیریت |
| UI Library | `Shared/Storefront/Components/...` | Componentهای مشترک |
| Localization | `Shared/Storefront/Application/Localization/StorefrontText.cs` | fa-IR/en |
| Project Context | `.opencode/context/PROJECT.md` | خلاصه تاریخچه توسعه |
| Solution | `OnlineShop.slnx` | نقشه پروژه |

### محدودیت شواهد
- دسترسی به دیتابیس Production وجود ندارد.
- موارد حقوقی/مالیاتی راستی‌آزمایی نشده‌اند.
- برخی صفحات BackOffice DemoStore است (in-memory، غیردائمی).

---

## فصل ۲۰: نتیجه‌گیری و ارزیابی پوشش

### ۲۰.1 میزان پوشش بررسی
تمام ۱۳ سرویس Backend، دو میزبان Blazor، کتابخانه Storefront، Shared Kernel و تست‌ها بررسی شده‌اند.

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
