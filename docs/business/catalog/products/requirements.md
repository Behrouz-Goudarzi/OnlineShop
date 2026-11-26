### ۴.۴ قابلیت‌های موجود (Evidence-based)

#### ۴.۴.1 کتالــگ (Catalog)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateProduct | `Services/Catalog/Catalog/Features/Products/Commands/CreateProduct/CreateProductEndpoint.cs` | POST `/api/catalog/products`، مجوز BackOffice، validates SalesUnit ∈ {Gram,Piece,Package,Bundle} |
| UpdateProductAdmin | `...Commands/UpdateProductAdmin/...` | PUT `/api/catalog/products/{id}/admin` — ذخیرهٔ اتمیک نام، توضیح، دسته، قیمت، سیاست وزنی و پله‌های تخفیف در یک تراکنش |
| CreateBundleItem | `...Commands/AddBundleItem/...` | افزودن جز به محصول پکیجی |
| ChangeProductPrice | `...Commands/ChangeProductPrice/...` | تغییر قیمت و ثبت در PriceHistory |
| AddDiscountPolicy | `...Commands/AddDiscountPolicy/...` | تخفیف pourcentage یا fixed با تاریخ شروع/پایان و اولویت |
| Publish/Archive Product | `...Commands/PublishProduct/...`, `ArchiveProduct/...` | تغییر وضعیت Draft↔Published↔Archived |
| GetProducts (public) | `...Queries/GetProducts/GetProductsEndpoint.cs` | GET `/api/catalog/products`، AllowAnonymous،フィルتر جستجو/دسته/واحد/وضعیت/صفحه‌بندی |
| GetProduct (public/admin) | `...Queries/GetProduct/GetProductEndpoint.cs` | GET `/api/catalog/products/{id}` و `/api/admin/catalog/products/{id}` |

**مدل کالا**: `Product` AggregateRoot با `QuantityPricingPolicy` (SalesUnit: Gram/Piece/Package/Bundle, pricePerUnit, minOrderQty, increment, discount tiers). `ProductPriceHistory` تاریخچه قیمت. `BundleItem` برای پکیج. `ProductImage` (حداقل یک تصویر پیش‌فرض). `ProductTag` (حداکثر 20 تگ، ۲-۶۴ کاراکتر). `RelatedProduct` (Similar/Complementary/CrossSell/UpSell، حداکثر 24). `DiscountPolicy` (General/Campaign/Seasonal، Percentage/FixedAmount، stackable/non-stackable).

**نکات مهم**:
- قیمت برای Gram ذخیره به صورت PricePerGram (PricePerKilogram / 1000).
- WeightQuantity واحد کانوینیکال Grams است.
- پاسخ عمومی قیمت "تومان" و پاسخ ادمین "USD" (تناقضone currency).
- `CatalogProductSnapshot` در `Shared/Contracts` برای خواندن سریع محصول در Cart/Orders.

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
