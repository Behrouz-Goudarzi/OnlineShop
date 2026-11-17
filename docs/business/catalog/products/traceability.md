## ۱. کاتالوگ محصولات (FR-CAT)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-CAT-001 | Existing | ایجاد محصول | `Services/Catalog/Catalog/Features/Products/Commands/CreateProduct/CreateProductHandler.cs`, `CreateProductEndpoint.cs` | پس از POST، محصول با وضعیت Draft در DB وجود داشته باشد | Implemented | — | دسته‌بندی |
| FR-CAT-002 | Existing | فروش وزنی (گرم/کیلوگرم) | `QuantityPricingPolicy.ByWeight`, `Product.Create` | ایجاد محصول وزنی و محاسبه قیمت بر اساس گرم | Implemented | Cart Quantity از نوع `int` (grams کسرانی پشتیبانی نمی‌شود) | — |
| FR-CAT-003 | Existing | فروش تعدادی (عدد) | `Product.CreateByPiece`, `SalesUnit.Piece` | ایجاد محصول عددی | Implemented | — | — |
| FR-CAT-004 | Existing | فروش بسته‌ای (Package) | `Product.CreatePackaged`, `SalesUnit.Package` | ایجاد محصول بسته‌ای | Implemented | — | — |
| FR-CAT-005 | Existing | فروش پکیجی (Bundle) | `Product.CreateBundle`, `BundleItem` | پ키ج با حداقل یک آیتم | Implemented | — | محصولات adhered |
| FR-CAT-006 | Existing | تاریخچه قیمت | `ProductPriceHistory`, `Product.ChangePrice` | هر تغییر قیمت با Reason و تاریخ در PriceHistory ثبت شود | Implemented | — | — |
| FR-CAT-007 | Existing | تخفیف پلکانی | `QuantityDiscountTier`, `DiscountPolicy.Apply` | tiers با MinQty و درصد ۰-۱۰۰ اعمال شوند | Implemented | — | — |
| FR-CAT-008 | Existing | وضعیت محصول (Draft/Published/Archived) | `ProductStatus`, `Product.Publish`, `Product.Archive`, `EnsureEditable` | Archivi 않은 قابل Edit؛ Archived قابل Publish نباشد | Implemented | — | — |
| FR-CAT-009 | Existing | دسته‌بندی شجره‌ای | `Category`, `CategoryConfiguration` | دسته با ParentId، Slug، Icon، Image | Implemented | — | — |
| FR-CAT-010 | Existing | تصویر محصول | `ProductImage`, `AddImage`, `SetDefaultImage` | چندین تصویر با Alt، ترتیب و پیش‌فرض | Implemented | — | — |
| FR-CAT-011 | Existing | تگ و محصولات مرتبط | `ProductTag` (max 20), `RelatedProduct` (max 24, 4 Kind) | تگ و Related با Kind و DisplayOrder | Implemented | — | — |
| FR-CAT-012 | Existing | جستجو و فیلتر محصولات | `GetProductsHandler`, `GetProductsEndpoint` | جستجو، فیلتر دسته/واحد/وضعیت، صفحه‌بندی | Implemented | — | — |
| FR-CAT-013 | Existing | خواندن لحظه‌ای (Snapshot) | `CatalogProductSnapshot`, `IProductSnapshotReader`, `CatalogProductSnapshotReader` | عکس trabaj برای Cart/Orders | Implemented | — | Catalog |
| DEC-CAT-001 | Proposed | SKU، بارکد، سری/باتچ، تاریخ انقضا | — | فیلدهای Food-safe در مدل محصول | Missing | GAP-012 | حقوقی مواد غذایی |

---
