# Project context

خلاصهٔ جاری پروژه؛ تاریخچهٔ قابل‌مشاهدهٔ هر کار در `.ai/conversations/` نگهداری می‌شود.

## ساختار و مرزبندی

- `OnlineShop` یک .NET 10 solution برای فروشگاه آنلاین است.
- کل سرویس Catalog در `Services/Catalog/Catalog/Catalog.csproj` قرار دارد. دامنه، Features، `CatalogDbContext`، کانفیگ‌های EF و Migrationها همگی داخل همین پروژه‌اند؛ Migrationها در `Services/Catalog/Catalog/Persistence/Migrations` هستند.
- `Catalog/Registration.cs`، `AddCatalogPersistence` را برای ثبت DbContext و `AddCatalogFeatures`/`MapCatalogCommands` را برای نصب قابلیت‌ها ارائه می‌کند.
- API composition root در `Presentations/Api/Registration.cs`، connection string `ConnectionStrings:Catalog` را از `Presentations/Api/appsettings.json` می‌گیرد و Registrationهای Catalog را فراخوانی می‌کند. EF design-time از startup project/API است؛ Factory سفارشی وجود ندارد.
- SQL Server و Pkcs packageهای provider-specific در Catalog فقط برای کامپایل Migrationها هستند و `PrivateAssets=all` دارند. API نیز SQL Server provider را برای اجرای برنامه reference می‌کند.
- Exception handling و Serilog در API و به‌صورت یک‌بار ثبت می‌شوند؛ Catalog و سرویس‌های دیگر آن‌ها را جداگانه register نمی‌کنند.
- کتابخانه‌ی مشترک backend در `Shared/Shared/Shared.csproj` قرار دارد و namespaceهای Seedwork، Kernel و Shared را نگه می‌دارد؛ EF Core، FluentValidation و ASP.NET Core FrameworkReference در همین پروژه استفاده می‌شوند. UI فروشگاه در کتابخانهٔ جداگانهٔ Storefront است.

## چارچوب فروشگاه Blazor

- `Shared/Storefront/Storefront.csproj` یک Razor class library مستقل و browser-compatible روی .NET 10 است؛ هیچ reference به Shared سمت سرور، EF یا Catalog ندارد.
- میزبان موجود `Presentations/WebApp` از نوع Blazor WebAssembly PWA باقی مانده و صفحه‌ها و routeها را در میزبان نگه می‌دارد و componentها، typed API clients و state مشترک را از Storefront مصرف می‌کند.
- `AddStorefront` تنظیمات API زنده را می‌خواند و callback اختیاری برای ثبت clientهای میزبان دارد؛ `WebApp.AddWebApp` انتخاب demo را با گزینهٔ میزبان انجام می‌دهد. demo فقط در appsettings.Development.json فعال است. production نیاز به BaseUrl معتبر دارد. قراردادهای endpointهای خرید نمونه‌اند؛ API فعلی Catalog فقط command دارد و با آن‌ها سازگار فرض نشده است.
- Cart mutationها و checkout در یک gate سری می‌شوند؛ پاسخ سرور مرجع totals است. کش ۳۰ ثانیه‌ای و deduplication فقط برای داده عمومی است. داده شخصی و token در browser storage نوشته نمی‌شود. سفارش demo هم در UI و هم در mock client رد می‌شود.
- منابع UI اصلی فارسی/آذربایجانی و RTL موجودند؛ متن editorial باقیمانده و محتوای محصول نیاز به ترجمه تکمیلی دارند.
- طبق درخواست جدید کاربر، قالب Glassmorphism به کارت‌ها، دسته‌بندی‌ها، hero/promotion و پنل‌های اصلی گسترش یافته است. توکن‌های روشن/تاریک و `ThemeSwitcher` در هدر سه حالت light/dark/system دارند؛ انتخاب غیرحساس تم با کلید `storefront-theme` ذخیره می‌شود، پیش از CSS بازیابی می‌شود و حالت system تغییرات OS را دنبال می‌کند. فقط همین preference در localStorage است؛ داده شخصی و توکن ذخیره نمی‌شوند. fallback آفلاین نیز از تم و استایل مشترک استفاده می‌کند.
- آخرین جهت بصری، ترکیب Neumorphism و Glassmorphism با مرجع Neumorphism.io است: لایهٔ `wwwroot/css/neumorphism.css` بعد از glass بارگذاری می‌شود؛ کارت‌ها/پنل‌ها سایهٔ دوطرفه، کنترل‌ها حالت convex و pressed/inset دارند. توکن‌های `--neu-*` برای دو تم و utilityهای `neu-raised`، `neu-inset`، `neu-convex` و `neu-concave` قابل مصرف‌اند. Build Release موفق و بدون خطا/هشدار است؛ Debug در آخرین اجرا به‌دلیل قفل DLL توسط Visual Studio شکست خورد و IDE دستکاری نشد. تغییر اخیر فقط CSS/مستندات است؛ تست‌های رفتاری قبلی دوباره اجرا نشدند.
- PWA میزبان shell نسخه‌بندی‌شده را cache می‌کند، API/private responseها را cache نمی‌کند و هنگام بازبودن tab قدیمی skipWaiting ندارد. Auth/renewal، payment، address editing و قرارداد واقعی خرید هنوز نیازمند backend هستند.
- راهنمای مصرف، endpointها، اجرا و استقرار: `Shared/Storefront/README.md`. تست‌ها: `Tests/Storefront.Tests`؛ ۲۴ تست .NET، ۶ تست worker و ۶ تست theme پاس شده‌اند؛ build WebApp بدون خطا/هشدار است. بررسی بصری/نصب واقعی مرورگر انجام نشده چون ارتباط افزونه Chrome برقرار نشد.

- UI عمومی اکنون در `Shared/Storefront/Components/UI` و namespace `OnlineShop.Storefront.Components.UI` است: ۹۰ کامپوننت شامل هر ۸۸ مورد درخواستی، با APIهای bind/callback؛ فاقد وابستگی به state فروشگاه یا ثبت backend. تزریق `StorefrontText` از imports ریشه به imports پوشه‌های مختص فروشگاه منتقل شده است.
- `ui.css` لایهٔ هفتم است: سطوح و انتخاب‌ها بدون بردر، گلس غالب و تم روشن/تاریک، موشن ۶۲۰–۸۵۰ms با reduced-motion؛ فوکوس کیبورد حفظ شده. گالری فارسی/RTL: `/components`؛ مستندات API و حدود قابلیت‌ها: `Shared/Storefront/UI-COMPONENTS.md`. نمودارها SVG بومی، جدول‌ها پردازش سمت کلاینت، تقویم/زمان/رنگ کنترل بومی مرورگر هستند.
- اعتبارسنجی آخر این UI: Release WebApp با صفر خطا/هشدار؛ ۴۴ تست .NET و ۱۹ تست JavaScript (۷ UI + ۶ theme + ۶ worker) موفق. گالری با HtmlRenderer نیز رندر شد؛ اتصال Chrome باز هم برقرار نشد و بررسی بصری واقعی همچنان انجام نشده است. تصمیم‌ها و گفت‌وگو: `.ai/conversations/2026-10-15-ui-components.md`.
- کنترل‌های فروشگاه در `Components/Store` اکنون تا حد ممکن از primitiveهای `Components/UI` (`SfButton`, `SfLink`, `SfSelect`, `SfTextField`, `SfImage`, `SfDialog/Drawer`, `SfAlert`, `SfSkeleton` و کنترل‌های آیکنی) استفاده می‌کنند؛ imports میزبان نیز namespaceهای `Components.Store.*` را ثبت می‌کنند. جزئیات: `.ai/conversations/2026-10-15-store-components-ui.md`.
- primitiveهای متنی/رسانه‌ای UI اکنون `Class` قابل ترکیب دارند و `SfTextField` برای مصرف inline گزینهٔ `HideLabel` دارد؛ این قرارداد در جست‌وجوی Store و CTAهای WebApp مصرف می‌شود.
- کارت محصول با ساختار ثابت تصویر/Badge/Wishlist/اطلاعات/قیمت/کنترل خرید تنظیم شده است؛ `SfBadge` بین حالت مستقل متنی و overlay روی child تفکیک می‌شود و CSS نهایی، لایه‌های glass و neu را روی badge، quantity، drawer و filter حفظ می‌کند.
- `SfSelect` در فرم bind و الگوی callback دستی (`Value`/`ValueChanged`) بدون خطای runtime کار می‌کند؛ در حالت بدون EditContext expression محلی پیش‌فرض می‌سازد.
- ظاهر `SfSelect` با قالب Glassmorphism/Neumorphism یکدست شده است: فلش سفارشی، surface شیشه‌ای، سایه inset/convex، focus و جهت RTL؛ فیلتر و select فوتر variant فشرده دارند.
- `SfSelect` دیگر popup native مرورگر ندارد؛ trigger و option list سفارشی با keyboard، وضعیت selected و glass surface رندر می‌شود.
- dropdown `SfSelect` جایگاه بازشدن را پس از render با `selectShouldOpenUp` تشخیص می‌دهد؛ پایین صفحه به بالا باز می‌شود، z-index/stacking context اصلاح شده و selected از hover تفکیک بصری دارد.
- `SfSelect` با listener مستقل بیرون‌کلیک بسته می‌شود و popup آن سطح تقریباً opaque (`--solid-surface` با sheen ملایم) دارد تا متن زیرین خوانایی را خراب نکند؛ listener هنگام dispose حذف می‌شود.
- محدودهٔ بیرون‌کلیک `SfSelect` اکنون کل root (trigger و option list) است؛ z-index فیلتر/section heading و footer نیز بالاتر از product grid قرار گرفته است.
- پک آیکون داخلی در `Components/UI/SfIcons.razor` و `SfIconCatalog.cs` توسعه یافته و نام‌های فروشگاه، ادمین و انبارداری را پوشش می‌دهد؛ `SfIconGallery` در `/components` جست‌وجو و انتخاب بصری نام آیکون را فراهم می‌کند.
- UI وزن‌فروشی از `ProductQuantityPolicy` موجود استفاده می‌کند: step/min/max، نمایش گرم/کیلو، tier تخفیف و قیمت نهایی در کارت و سبد؛ demo client نیز سقف و validation مخصوص وزن دارد.
- دکمهٔ افزودن کارت از overload محصول استفاده می‌کند تا محصول وزنی با `MinimumQuantity` معتبر (نه مقدار ثابت ۱) وارد سبد شود.
- آیکون‌های معنایی WebApp، BackOffice، Store و primitiveهای UI از `SfIcons`/`SfIconCatalog` مصرف می‌شوند؛ glyphهای متنی اصلی navigation، cart، theme، quantity، wishlist، category و admin brand حذف شده‌اند.
- Catalog اکنون `Features/Queries` دارد: `GetProducts` برای جست‌وجو/فیلتر/صفحه‌بندی و `GetProduct` برای جزئیات کامل؛ هر دو فقط `IReadDbContext` مصرف می‌کنند و با `MapCatalogQueries` جدا از commandها ثبت می‌شوند. جزئیات: `.ai/conversations/2026-10-15-catalog-queries.md`.
- WebApp به API روی `https://localhost:7126/` متصل شده، `UseDemoApi=false` است، endpoint محصولات روی `api/catalog/products` قرار دارد و CORS برای پورت‌های WebApp ثبت شده است؛ API فعلاً فقط read محصول Catalog را پوشش می‌دهد و cart/category/order/account هنوز endpoint واقعی ندارند.
- BackOffice نیز به `https://localhost:7126/` متصل شده است؛ `CatalogApiClient` تمام commandهای Catalog را پوشش می‌دهد و صفحهٔ Products عملیات create/update price/details، tier تخفیف، publish/archive، image، bundle و discount policy را از UI ارسال می‌کند. CORS پورت‌های BackOffice نیز ثبت شده است.
- `Enumeration.GetAll` در Shared هر دو الگوی static field و static property را resolve می‌کند؛ برای خواندن valueهای `ProductStatus` ذخیره‌شده (از جمله `Published=2`) ضروری است. جزئیات: `.ai/conversations/2026-10-15-catalog-enumeration-read.md`.
- مدل Rich Domain دسته‌بندی در `Catalog/Domain/Categories` افزوده شد: aggregate `Category`، `CategoryId`، `CategorySlug`، `CategoryIcon`، `CategoryImage` و event ایجاد؛ قواعد تغییر نام/slug/icon/image/توضیحات/ترتیب، وضعیت active و parent در aggregate هستند. EF mapping و migration `AddCatalogCategories` جدول Categories و index/reference بدون FK برای `Products.CategoryId` را اضافه می‌کند؛ CategoryId به Kernel منتقل نشده چون مفهوم Catalog است. جزئیات: `.ai/conversations/2026-10-15-catalog-category-domain.md`.
- Product Domain برای recommendation دو لایه دارد: `ProductTag` برای discovery/similarity و `RelatedProduct` curated با `RelatedProductKind` (Similar/Complementary/CrossSell/UpSell) و display order؛ این referenceها ProductId دارند ولی navigation/FK ندارند. persistence آن‌ها هنوز اضافه نشده است.
- Command/queryهای Category و recommendation تکمیل شدند: API دسته‌ها را list/create/update می‌کند و API محصول replace tag و add/remove related product دارد؛ BackOffice صفحهٔ `/categories` و کنترل‌های Tag/Related Product در editor محصول را مصرف می‌کند. migration `AddProductTagsAndRelatedProducts` نیز روی دیتابیس اعمال شده است.
- دیتابیس Catalog با `dotnet ef database update` ایجاد شده و migrationهای `InitialCatalog` و `AddCatalogCategories` اعمال شده‌اند؛ راهنمای add/remove/update و script در `Services/Catalog/Catalog/DATABASE-MIGRATIONS.md` و جزئیات اجرا در `.ai/conversations/2026-10-15-catalog-database-update.md` است.

## قراردادهای مهم

- Catalog از الگوی aggregate-first/CQRS-second استفاده می‌کند: `Features/Products/{Commands,Queries}` و `Features/Categories/{Commands,Queries}`؛ هر folder یک vertical slice با endpoint/handler/request/response/validator کنار هم است. راهنما: `Services/Catalog/Catalog/Features/README.md`.
- سرویس مستقل `Services/Inventory/Inventory/Inventory.csproj` برای bounded context موجودی اضافه شد: locations فروشگاه/منزل/انبار، supplierهای بنکدار/تولیدکننده/توزیع‌کننده، purchase receipt و stock ledger immutable. Inventory فقط `CatalogProductId` محلی دارد و به Catalog reference نمی‌دهد؛ هنوز migration/API workflow ندارد. جزئیات: `.ai/conversations/2026-10-15-inventory-service-foundation.md`.
- Inventory اکنون persistence و migration `InitialInventory` روی LocalDB، APIهای location/supplier/purchase receipt/ledger و BackOffice متصل به `InventoryApiClient` دارد. BackOffice در `/inventory` محل نگهداری، تأمین‌کننده و receipt خرید را ثبت و موجودی/ledger را نمایش می‌دهد.
- راهنمای migrationهای Inventory در `Services/Inventory/Inventory/Persistence/DATABASE-MIGRATIONS.md` است؛ `OnlineShopInventory` اکنون تا `InitialInventory` به‌روز است.
- همهٔ entityهای دارای identity در `CatalogDbContext` و `InventoryDbContext` DbSet دارند (Catalog: Product، ProductImage، BundleItem، ProductPriceHistory، DiscountPolicy، RelatedProduct، Category؛ Inventory: StockLocation، Supplier، PurchaseReceipt، PurchaseReceiptLine، StockLedgerEntry). Owned value objectها (Money، InventoryQuantity، Slug/Icon/Image، policy/tier، ProductTag) طبق قاعدهٔ EF DbSet ندارند. `EfDbContext.Query<T>` پیش از query، mapping را بررسی و خطای واضح می‌دهد. `has-pending-model-changes` برای هر دو context «بدون تغییر» است و migration جدیدی لازم نشد.
- Minimal API و static handlerها استفاده می‌شوند؛ بدون MediatR. Validation با `ValidationEndpointFilter<TRequest>` انجام می‌شود.
- برای تغییر ساختار ابتدا `AGENTS.md` و این خلاصه را بخوانید؛ سپس فقط بخش مرتبط از conversation log را بررسی کنید و تاریخچه‌های قبلی را حذف نکنید.

## وضعیت جاری

- Migration اولیه `InitialCatalog` در `Services/Catalog/Catalog/Persistence/Migrations` است.
- `dotnet ef` با `--project Services/Catalog/Catalog/Catalog.csproj --startup-project Presentations/Api/Api.csproj --context CatalogDbContext` اجرا می‌شود.
- آخرین بررسی: کل solution build می‌شود و EF گزارش می‌دهد Migration با مدل همگام است.

## گفت‌وگوهای مرتبط

- `.ai/conversations/2026-10-13-catalog-feature-endpoints.md`
- `.ai/conversations/2026-10-15-catalog-migration.md`
- `.ai/conversations/2026-10-15-catalog-appsettings-ef-design.md`
- `.ai/conversations/2026-10-15-catalog-service-isolation.md` (طرح‌های میانیِ superseded؛ برای وضعیت نهایی، فایل بعدی را بخوانید)
- `.ai/conversations/2026-10-15-catalog-persistence-boundary.md` (تصمیم نهایی)
- `.ai/conversations/2026-10-15-ai-context-cleanup.md`
- `.ai/conversations/2026-10-15-solution-build.md`
- `.ai/conversations/2026-10-15-storefront-framework.md`
- `.ai/conversations/2026-10-15-glass-dark-light.md`
- `.ai/conversations/2026-10-15-neumorphism-glass.md`
- `.ai/conversations/2026-10-15-stronger-glass.md`: Glass now dominates the hybrid theme: lower surface opacity in light/dark, 30px panel blur (22px cards), translucent sheen and rim, softer neumorphic shadows. Release WebApp build passed with zero warnings/errors.


## جداسازی میزبان‌ها و قالب ادمین (۲۰۲۶-۱۰-۱۵)

- Storefront هیچ route یا demo provider ندارد؛ `Presentations/WebApp/Pages` مالک صفحات فروشگاه و گالری است. کلاینت نمایشی در `WebApp/Infrastructure/Demo` و تصویرهای نمونه در `WebApp/wwwroot/images` هستند. CSS گالری در میزبان است. `UseDemoApi` در `WebAppOptions` قرار دارد؛ AddStorefront فقط clientهای واقعی یا callback معرفی‌شدهٔ میزبان را ثبت می‌کند.
- اجزای عمومی در `Components/UI`، فروشگاهی در `Components/Store` و ادمین در `Components/Admin` هستند. Storefront به هیچ‌یک از میزبان‌ها وابسته نیست.
- `Presentations/BackOffice` میزبان Blazor WASM PWA مستقل و عضو solution است؛ تنها ProjectReference آن Storefront است. هشت صفحه: داشبورد، محصولات، سفارش‌ها، مشتریان، موجودی، گزارش‌ها، تنظیمات و نمونهٔ کامپوننت‌ها. مسیر اجرا http://localhost:5091 با launch profile http است.
- ۱۴ کامپوننت مشترک Admin: Shell، Sidebar، TopBar، ThemeSwitcher، PageHeader، Panel، MetricCard، StatusBadge، DataTable، FilterBar، ActivityFeed، EmptyState، FormSection و ChartCard. بدون وابستگی به state فروشگاه یا داده‌های میزبان. استایل opt-in در `css/admin.css` بعد از storefront.css، RTL فارسی، گلس/نئون، تم روشن/تاریک/سیستم، بدون بردر، حرکت آرام و reduced-motion.
- BackOfficeDemoStore فقط در میزبان و حافظه است؛ فرم محصول، تغییر وضعیت سفارش، موجودی و تنظیمات آزمایشی کار می‌کنند و با reload پاک می‌شوند. API ادمین، احراز هویت و مجوزها پیاده‌سازی نشده‌اند؛ داده‌ها صریحاً نمایشی معرفی شده‌اند. کلید غیرحساس تم مشترک است؛ دادهٔ ادمین persist نمی‌شود.
- نمودار عمومی Palette اختیاری دارد و رنگ پیش‌فرض قبلی را حفظ می‌کند؛ AdminChartCard پالت نئون معرفی می‌کند. worker انتشار BackOffice فقط asset manifest و routeهای خودش را cache می‌کند، با prefix مستقل `storefront-admin-shell-`؛ درخواست API، mutation و Authorization عبور می‌کند.
- اعتبارسنجی این تغییر: ۵۷ تست .NET و ۲۱ تست JavaScript موفق؛ تست‌ها هر هشت صفحه را رندر، مرز اسمبلی‌ها و validation داده‌های نمونه را بررسی می‌کنند. Release publish BackOffice موفق است؛ wasm-tools نصب نیست و publish بهینه‌سازی WASM را پیشنهاد می‌کند. بررسی بصری مرورگر به علت قطع اتصال Chrome انجام نشد.
- راهنما: `Shared/Storefront/ADMIN-COMPONENTS.md` و `Presentations/BackOffice/README.md`. تاریخچه: `.ai/conversations/2026-10-15-host-framework-separation.md` و `.ai/conversations/2026-10-15-backoffice-glass-neon.md`.


- رفتار فعلی فوکوس و فشار (۲۰۲۶-۱۰-۱۵، جایگزین افکت‌های قبلی): text input و جست‌وجو هنگام فوکوس رنگ پس‌زمینه را حفظ می‌کنند؛ فقط سایهٔ فوکوس ملایم و بدون بردر دارند، با فوکوس مشترک دور آیکن/متن جست‌وجو. نور متحرک فقط برای select مانده است. هاله/موج قرمز اعتبارسنجی حذف شده؛ پیام‌ها و invalid/ARIA معتبر باقی‌اند. SfSelect کلاس اعتبارسنجی InputBase را دارد. press-feedback.css/js فقط دکمه‌ها و لینک‌های دکمه‌ای را با translate=1px و scale=.99 و inset کم فرو می‌برد؛ transform قبلی active خنثی می‌شود تا عمق جمع نشود. checkbox/radio/rating، لینک عادی و input از press خارج‌اند. عمل دکمه پس از رهاکردن و reduced-motion همچنان رعایت می‌شود. اعتبارسنجی آخر: ۲۳ تست JS مرتبط موفق؛ تغییر CSS/JS است، بیلد .NET قبلی ۵۸ تست موفق داشت. مرورگر بصری همچنان بررسی نشده است. تصمیم نهایی: `.ai/conversations/2026-10-15-subtle-buttons-neutral-fields.md`؛ تاریخچهٔ قبلی: `2026-10-15-input-focus-light.md` و `2026-10-15-field-validation-press.md`.

- اصلاح لایه‌بندی Storefront footer: `#main-content` دارای stacking context مستقل در z-index=0 است؛ فوتر در لایهٔ ۱۰ قرار دارد و منوهایش به بالا باز می‌شوند. z-index داخلی مرتب‌سازی/فیلتر در محدودهٔ محتوا می‌ماند؛ هدر ۲۰ و نوار موبایل ۳۰ بالاترند. هنگام وجود SfOverlay باز در محتوا، لایهٔ محتوا ۸۰ می‌شود تا overlay روی فوتر نیز قرار بگیرد. CSS مشترک `ui.css` اصلاح شد؛ بدون تغییر قرارداد کامپوننت‌ها یا صفحات. تاریخچه: `.ai/conversations/2026-10-15-footer-stacking.md`.

- برای جلوگیری از resolve شدن context اشتباه در DI، Catalog و Inventory اکنون قراردادهای scoped جداگانهٔ `ICatalogDbContext` و `IInventoryDbContext` دارند؛ endpointهای هر bounded context مستقیماً قرارداد context خود را مصرف می‌کنند. جزئیات: `.ai/conversations/2026-10-16-dbset-product-model.md`.
- `StockLedgerEntry.IsInbound` اکنون در EF به‌صورت ستون `bit` نگاشت شده تا aggregation موجودی روی SQL Server ترجمه شود؛ migration `AddStockLedgerDirection` ایجاد شده و قبل از استفاده باید database update اجرا شود. جزئیات همان conversation log است.
- فیلدهای شناسه در دیتااینتری BackOffice دیگر GUID خام نمی‌گیرند: دستهٔ محصول، محصول مرتبط، bundle، دستهٔ والد و فرم رسید انبار (تأمین‌کننده/محل/کالا) با `SfSelect` و گزینه‌های API پر می‌شوند. build BackOffice موفق است.
- نمایش شناسه‌های خام در BackOffice نیز حذف/جایگزین شد: نام محصول و دسته در Catalog، نام کالا و محل در Inventory و عناوین قابل‌فهم در صفحات نمونه نمایش داده می‌شوند. build BackOffice موفق است.
- bounded context مستقل Accounting افزوده شد: حساب‌ها، اسناد دوطرفه، ردیف‌های بدهکار/بستانکار و تراز آزمایشی با APIهای `/api/accounting/*`؛ migration `InitialAccounting` اعمال شده و database `OnlineShopAccounting` ساخته شده است. راهنما: `Services/Accounting/Accounting/DATABASE-MIGRATIONS.md`.
- BackOffice اکنون صفحهٔ `/accounting` دارد: فهرست سرفصل‌ها، ایجاد حساب، ثبت سند متوازن با ردیف‌های بدهکار/بستانکار و نمایش تراز آزمایشی؛ `AccountingApiClient` و آیتم منوی حسابداری نیز اضافه شده‌اند.
- projection گزارش تراز آزمایشی Accounting اصلاح شد؛ `AccountType.ToString()` دیگر داخل LINQ قابل‌ترجمهٔ SQL نیست و پس از materialize شدن نتایج اجرا می‌شود.
- ساختار Accounting با قرارداد Catalog همسان است: featureهای vertical slice (`Commands`/`Queries`)، validation با FluentValidation و `ValidationEndpointFilter`، enumها در Enumerations و entityهای فرعی در Entities. راهنما: `Services/Accounting/Accounting/Features/README.md`.
- bounded context مستقل Orders افزوده شد: aggregate سفارش و اقلام، وضعیت‌های Draft/Confirmed/Processing/Shipped/Delivered/Cancelled، APIهای `/api/orders` و migration `InitialOrders` روی database `OnlineShopOrders`. صفحهٔ `/orders` در BackOffice به `OrdersApiClient` و API واقعی متصل است و فرم ایجاد سفارش و تغییر وضعیت دارد. راهنما: `Services/Orders/Orders/Features/README.md`.
- bounded context مستقل Payments افزوده شد: کانال‌های OnlineGateway، PosCash و PosWelfare با اتصال به سرفصل Accounting؛ APIهای `/api/payments/channels` و database `OnlineShopPayments` با migration `InitialPayments`. Order دارای `PaymentChannelId` و migration `AddPaymentChannel` است. BackOffice صفحهٔ Orders تنظیم روش پرداخت، انتخاب کانال، مشتری پیش‌فرض قابل‌ویرایش و افزایش وزن/تعداد کالا با هر بار افزودن را دارد.
- bounded context مستقل Cart افزوده شد: cart server-authoritative با snapshot خواندن Catalog، APIهای `/api/cart`، database `OnlineShopCart` و migration `InitialCart`. `CartApiClient` در WebApp header session-scoped `X-Cart-Id` می‌فرستد؛ قیمت client trusted نیست و cart token در browser storage persist نمی‌شود. راهنما: `Services/Cart/Cart/Features/README.md` و `DATABASE-MIGRATIONS.md`.
- validation تغییرات Cart: build BackOffice و ۵۸ تست Storefront موفق؛ `has-pending-model-changes` برای Cart بدون تغییر اضافی گزارش شد. clientهای واقعی Orders/Payments/Accounting در صفحهٔ Orders به‌صورت اختیاری resolve می‌شوند تا host-only rendering تستی حفظ شود.
- checkout با Cart server-authoritative هماهنگ شد؛ `CartStateService` snapshot اقلام را به Orders می‌دهد و نبود payment channel باعث ثبت Draft می‌شود، نه تأیید پرداخت جعلی.
- خطاهای Cart اصلاح شدند: snapshot Catalog به‌جای `Status.Name` با `Status.Id == 2` فیلتر می‌شود؛ حذف line صریحاً انجام می‌شود و concurrency به `409 Conflict` تبدیل می‌گردد. Cart migration با مدل همگام است.
- bounded context مستقل Identity افزوده شد: ASP.NET Core Identity، کاربران/نقش‌های `Customer`/`BackOffice`/`Admin`، JWT کوتاه‌مدت، refresh token چرخشی با hash، policyهای `BackOffice` و `Customer` و migration `InitialIdentity` روی `OnlineShopIdentity`. APIهای auth در `/api/auth/*` و فهرست کاربران در `/api/users` هستند؛ WebApp و BackOffice صفحهٔ login و bearer handler دارند. کلید signing برای production باید از secret store/environment بیاید.
- تنظیمات Identity اصلاح شد: `Authentication` از داخل `ConnectionStrings` خارج و در ریشهٔ `appsettings.json` قرار گرفت؛ `OnlineShopIdentity` با migration `InitialIdentity` up-to-date است.
- قاعدهٔ سراسری دامنه: تمام Enumerationها باید با static instance مقایسه شوند (`x.Status == ProductStatus.Published`، `x.SalesUnit == SalesUnit.Gram`) و مقایسهٔ hard-coded با `Id` یا `Name` ممنوع است؛ StronglyTyped IDها نیز باید با type/value object خودشان مصرف شوند، نه primitiveهای hard-coded. Queryهای Catalog اصلاح شدند و این قاعده برای featureهای جدید الزامی است.
- Swagger UI برای API فعال شد: در Development مسیر `/swagger` و JSON سند `/swagger/v1/swagger.json` در دسترس است؛ OpenAPI built-in قبلی نیز حفظ شده است.
- WebApp زبان پیش‌فرض `fa-IR` و تنها زبان دوم `en-US` دارد؛ گزینهٔ آذری حذف شد و HTML اولیه نیز RTL/فارسی است. مسیرهای واقعی Catalog، Categories، Cart، Orders و Account در Storefront تنظیم شده‌اند؛ Account به `/api/auth/me` و checkout به قرارداد واقعی `/api/orders` متصل است. endpointهای آدرس/زمان ارسال، wishlist و promotion هنوز در بک‌اند وجود ندارند و UI به سرویس نمونهٔ آن‌ها درخواست نمی‌فرستد. جزئیات: `.ai/conversations/2026-10-16-webapp-localization-api-wiring.md`.
- Identity اکنون login اختصاصی BackOffice، OTP request/verify، تغییر رمز و ویرایش DisplayName دارد؛ هر دو UI فرم password/OTP و حساب کاربری دارند. OTP در Development مقدار `developmentCode` برمی‌گرداند و در Production فقط باید با provider ایمیل/SMS ارسال شود. سفارش‌های جدید Customer با email claim ثبت می‌شوند و query سفارش برای Customer فیلتر هویتی دارد. Wishlist هنوز endpoint durable بک‌اند ندارد؛ جزئیات: `.ai/conversations/2026-10-16-auth-profile-otp.md`.
- ممیزی UI/UX WebApp انجام شد: `StorePageHeader` قابل‌استفادهٔ مجدد اضافه شد، لینک‌های داخلی فروشگاه ریشه‌ای شدند، Login semantic و busy/OTP-aware شد، نظر محصول با primitiveهای UI پیاده شد و شکست سرویس comment دیگر نمایش محصول را مختل نمی‌کند. Build Release موفق و بدون warning/error بود؛ Refit به‌دلیل مناسب‌بودن abstraction typed فعلی اضافه نشد. جزئیات: `.ai/conversations/2026-10-16-webapp-ui-ux-audit.md`.
- Routerهای WebApp و BackOffice اکنون الزام ورود دارند: همهٔ routeهای BackOffice و routeهای خصوصی WebApp قبل از render به Login می‌روند؛ لینک ورود/حساب در هدر WebApp و خروج در هدر BackOffice قرار گرفت. Login BackOffice به endpoint role-specific متصل است. پاسخ Catalog API با curl بررسی شد و 200 است؛ خطای دادهٔ سفارش بدون Bearer به‌دلیل RequireAuthorization طبیعی است. جزئیات: `.ai/conversations/2026-10-16-host-auth-api-errors.md`.
- `IdentitySeeder` اکنون علاوه بر Roleها، سه حساب توسعه‌ای Admin، BackOffice و Customer را به‌صورت idempotent seed می‌کند؛ Admin نقش BackOffice را نیز دارد. جزئیات: `.ai/conversations/2026-10-16-identity-seed-accounts.md`.
- `AuthApiClient` در BackOffice اکنون در DI ثبت است؛ کلاینت احراز هویت Storefront نیز bearer handler دارد تا درخواست‌های `/api/auth/me` و تغییر رمز پس از ورود بدون 401 ارسال شوند. جزئیات: `.ai/conversations/2026-10-16-auth-client-registration.md`.
- Login WebApp ورودی email را trim می‌کند، خطاهای ارتباطی را قابل‌فهم نمایش می‌دهد و با تغییر AuthSession، Router و هدر به‌درستی refresh می‌شوند. هدر/Drawer سبد badge تعداد و لینک مستقیم صفحهٔ سبد را دارند؛ جزئیات: `.ai/conversations/2026-10-16-webapp-login-cart-ux.md`.
- startup فروشگاه دیگر برای wishlist endpoint پیاده‌سازی‌نشده درخواست نمی‌فرستد؛ Cart client در صورت 409 یک‌بار snapshot سرور را می‌خواند و mutation را retry می‌کند. جزئیات: `.ai/conversations/2026-10-16-webapp-cart-conflict-startup.md`.

## اجرای اصلاحات Rich Domain (۲۰۲۶-۱۰-۱۷)

- `ValueObject.Equals` اکنون type را نیز در برابری لحاظ می‌کند.
- `EfDbContext` رویدادهای Aggregateهای tracked را پس از SaveChanges پاک و از طریق `IDomainEventDispatcher` dispatch می‌کند؛ dispatcher در API ثبت شده است.
- Orders قیمت/نام محصول را از client معتبر نمی‌داند و با `IProductSnapshotReader` از Catalog snapshot می‌گیرد؛ Order، OrderLine، Product و PaymentChannel IDهای strongly-typed دارند و transition/duplicate invariant اضافه شده است.
- Cart به sliceهای جداگانهٔ query/command تفکیک شده و Cart/CartLine/Product IDهای strongly-typed دارند.
- Accounting و Payments IDهای strongly-typed و invariantهای دامنهٔ بیشتری دارند.
- Engagement به Aggregate، strongly-typed ID، `IEngagementDbContext`، `EfDbContext` و featureهای جداگانهٔ Favorites/Comments منتقل شده و migration `RichEngagementDomain` دارد.
- عملیات دریافت PurchaseReceipt در Inventory نیز به `ReceivePurchaseReceiptHandler` و `ReceivePurchaseReceiptEndpoint` جدا شد؛ سایر عملیات Inventory از قبل feature-per-operation بودند و mapping آن‌ها در Registration باقی مانده است.
- Catalog در discriminatorهای command از `Enumeration.FromName` و instanceهای Enumeration استفاده می‌کند.
- تست مستقل `Tests/Domain.Tests` با ۸ تست invariant/dispatcher به solution اضافه شده است.
- اعتبارسنجی: build پروژه‌های service و API موفق، تست‌های Domain با ۸ تست موفق، و `has-pending-model-changes` برای Engagement بدون تغییر. build کامل solution همچنان به خطاهای قبلی `Presentations/WebApp/Pages/ContentPage.razor` از کار موازی Content برخورد می‌کند.
- bounded context مستقل Engagement اضافه شد: Wishlist/Favoriteهای durable کاربر و Commentهای محصول با migration `InitialEngagement` روی database `OnlineShopEngagement`؛ endpointهای `/api/wishlist` و alias `/api/favorites`، ثبت/خواندن نظر و moderation ادمین فعال‌اند. WebApp علاقه‌مندی و نظر محصول را مصرف می‌کند و BackOffice صفحهٔ `/comments` برای بررسی/تأیید دارد. جزئیات: `.ai/conversations/2026-10-16-wishlist-favorite-comments.md`.
- bounded context مستقل Content افزوده شد: aggregate غنی `ContentPage` با `ContentKind` برای صفحهٔ عادی/وبلاگ/خبر/مجله، slug/SEO/خلاصه/تصویر، چرخهٔ Draft/Published/Archived و API عمومی/BackOffice در `/api/content/*` و `/api/admin/content/*`. دیتابیس `OnlineShopContent` و migration `InitialContent` ایجاد شده‌اند؛ راهنما در `Services/Content/Content/DATABASE-MIGRATIONS.md` و قراردادها در `Services/Content/Content/Features/README.md` است. BackOffice صفحهٔ `/content` و WebApp route داینامیک `/content/{slug}` نیز اضافه شده‌اند؛ sanitization/renderer پیشرفتهٔ Markdown یا HTML هنوز نیازمند تصمیم محصول است.
- Content با الگوی Catalog همسان شد: `Features/Pages/{Commands,Queries}` به‌صورت vertical slice، `IContentDbContext` مبتنی بر `IReadDbContext/IWriteDbContext`، validatorهای FluentValidation و ثبت جداگانهٔ `MapContentCommands`/`MapContentQueries` دارد. `ContentPage` اکنون `PagePlacement` برای Home/Product/About/Contact/FAQ/Policies/Shipping، `ProductId` اختیاری، featured و sort order دارد؛ query `GET /api/content/placements/{placement}` تنظیمات publish‌شدهٔ صفحهٔ اصلی و محصول را ارائه می‌کند. Migration `AddPagePlacements` ساخته و روی `OnlineShopContent` اعمال شده است. جزئیات: `.ai/conversations/2026-10-18-content-ddd-cqrs.md`.

## آخرین ممیزی معماری DDD (۲۰۲۶-۱۰-۱۶)

- Catalog الگوی مرجع Rich Domain پروژه است؛ ممیزی کل solution نشان داد Engagement، سفارش‌گذاری client-trusted و dispatch رویدادهای دامنه نیازمند اصلاح معماری هستند و Cart/Orders/Accounting/Payments نیز هنوز از نظر strongly-typed ID و یکدستی feature slice با Catalog فاصله دارند. جزئیات: `.ai/conversations/2026-10-16-ddd-rich-domain-audit.md`.
