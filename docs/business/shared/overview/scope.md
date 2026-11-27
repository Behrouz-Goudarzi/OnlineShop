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
- فروشگاه (WebApp.React) در حالت Production نیاز به `VITE_API_BASE_URL` معتبر و HTTPS دارد.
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
| `Presentations/WebApp.React` | فروشگاه مشتری با React + TypeScript (PWA، SEO/GEO/AEO)؛ پروژهٔ Blazor `Presentations/WebApp` حذف شده است |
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
- **Frontend**: فروشگاه React + TypeScript PWA (`Presentations/WebApp.React`) و پنل مدیریت Blazor WebAssembly PWA؛ ارتباط با API از طریق HTTP و نگهداری نشست در سمت کلاینت.
- **Authentication**: JWT Bearer (15 دقیقه)، Refresh Token (14 روز)، hashed در دیتابیس.
