# REQUIREMENTS-TRACEABILITY-fa-IR.md

> ماتریس ردیابی نیازمندی‌های پروژه OnlineShop  
> وضعیت: Draft — ۱۴۰۵/۰۸/۰۱

## نحوه خواندن
هر سطر یک نیازمندی است. `منبع` نشان می‌دهد نیازمندی از کجا استخراج شده است (`Existing` = از کد/قرارداد استخراج، `Inferred` = استنباط‌شده، `Proposed` = پیشنهادی، `External` = مقررات/خارجی). `وضعیت پوشش` بر اساس طبقه‌بندی فصل ۱۱ سرسندی است. `شواهد` مسیر فایل یا کلاس مربوط است.

---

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

## ۲. سبد خرید (FR-CRT)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-CRT-001 | Existing | افزودن به سبد | `AddCartItemEndpoint`, `Cart.Add`, `CartLine.Set` | Min/Max/Increment اعتبار سنji شود | Implemented | Quantity از نوع `int` (grams کسرانی) | Catalog Snapshot |
| FR-CRT-002 | Existing | به‌روزرسانی مقدار سبد | `SetCartItemQuantityEndpoint`, `Cart.Set` | مقدار جدید با قوانین محصول سازگار باشد | Implemented | — | — |
| FR-CRT-003 | Existing | حذف از سبد | `RemoveCartItemEndpoint`, `Cart.Remove` | سطر حذف شود | Implemented | — | — |
| FR-CRT-004 | Existing | خواندن سبد | `GetCartEndpoint`, `CartMapper.Map` | Tổng، تخفیف، DeliveryFee (فعلاً ۰)، Total | Implemented | DeliveryFee همیشه ۰ | Shipping Quote |
| FR-CRT-005 | Existing | هم‌زمانی سبد | `CartEndpointSupport.SaveAsync` (DbUpdateConcurrencyException → 409) | در صورت Collision، 409 برگرداند | Implemented | — | — |
| DEC-CRT-001 | Proposed | Quantity سبد decimal | — | پشتیبانی grams کسرانی | Missing | DEC-CRT-001 | — |

---

## ۳. سفارش (FR-ORD)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-ORD-001 | Existing | ثبت سفارش آنلاین | `CreateOrderHandler`, `CreateOrderEndpoint` | سطر از Snapshot، Customers nullable، Confirm ⇒ PaymentChannelId | Implemented | بدون بررسی موجودی، بدون Trांanza پرداخت | Catalog Snapshot, PaymentChannel |
| FR-ORD-002 | Existing | تغییر وضعیت سفارش | `Order.ChangeStatus`, `ChangeOrderStatusHandler` | Transitionهای مجاز فقط؛ InvalidTransition → 409 | Implemented | — | — |
| FR-ORD-003 | Existing | خواندن سفارش‌ها | `GetOrdersEndpoint`, `GetOrdersHandler` | لیست با فیلتر/صفحه‌بندی | Implemented | — | — |
| FR-ORD-004 | Existing | محاسبه جمع سفارش | `Order.Total`, `OrderLine.Total` | Total = Sum(Lines.Total) + ShippingFee | Implemented | — | — |
| DEC-ORD-001 | Proposed | بررسی موجودی قبل از Confirm | — | موجودی کافی باشد | Missing | GAP-002 | Inventory |
| DEC-ORD-002 | Proposed | تایید پرداخت قبل از Confirm | — | پرداخت Validate شده باشد | Missing | GAP-001 | Payments |

---

## ۴. پرداخت (FR-PAY)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-PAY-001 | Existing | تعریف کانال پرداخت | `PaymentChannel`, `CreatePaymentChannelHandler`, `PaymentChannelKind` | OnlineGateway/PosCash/PosWelfare با Provider | Implemented | — | Accounting (AccountingAccountId) |
| FR-PAY-002 | Missing | تراکنش پرداخت | — | PaymentTransaction با وضعیت/مبلغ/شناسه درگاه | Missing | GAP-001 | درگاه خارجی |
| FR-PAY-003 | Missing | Callback و Idempotency | — | Callback تکراری دو بار procesos شود | Missing | GAP-001 | درگاه خارجی |
| FR-PAY-004 | Missing | استرداد وجه | — | Refund کامل/جزئی | Missing | GAP-008 | — |

---

## ۵. انبار (FR-INV)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-INV-001 | Existing | مدیریت محل نگهداری | `StockLocation`, `CreateStockLocation` | محل با نوع و آدرس | Implemented | — | — |
| FR-INV-002 | Existing | تأمین‌کننده | `Supplier` | تأمین‌کننده با نوع | Implemented | — | — |
| FR-INV-003 | Existing | رسید خرید | `PurchaseReceipt`, `PurchaseReceiptLine` | رسید با Invoice، Supplier، Lines، Currency ISO4217 | Implemented | — | — |
| FR-INV-004 | Existing | دریافت رسید و ثبت Ledger | `ReceivePurchaseReceipt`, `PurchaseReceiptReceivedDomainEvent` | StockLedgerEntry Inbound ثبت شود | Implemented | — | — |
| FR-INV-005 | Existing | دفتر حقوق انبار | `StockLedgerEntry`, `StockMovementKind` | SignedQuantity، Kind، OccurredAt، Reference | Implemented | — | — |
| FR-INV-006 | Missing | بررسی موجودی در زمان سفارش | — | قبل از Confirm، موجودی کافی باشد | Missing | GAP-002 | Orders |
| FR-INV-007 | Missing | رزرو و آزادسازی موجودی | — | پس از پرداخت رزرو، پس از لغو آزاد | Missing | GAP-002 | Orders, Payments |
| FR-INV-008 | Partial | اصلاح موجودی با دلیل | `StockMovementKind.Adjustment` تعریف شده، API Adjustment غایب | اصلاح با دلیل ثبت شود | Partial | GAP-INV-ADJUST | — |
| DEC-INV-001 | Proposed | سیاست رزرو سخت/نرم | — | تصمیم قطعی | Missing | DEC-INV-001 | — |

---

## ۶. حمل‌ونقل (FR-SHP)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-SHP-001 | Existing | تعریف روش ارسال | `ShippingMethod`, `Features/Methods` | Courier/Post/Pickup، BaseFee، FreeOverAmount | Implemented | — | — |
| FR-SHP-002 | Existing | منطقه و بازه تحویل | `ShippingZone`, `DeliverySlot` | استان/شهر، روز، ساعت، ظرفیت | Implemented | — | — |
| FR-SHP-003 | Existing | قیمت‌نامه ارسال | `Features/Quotes/Queries/GetShippingQuote`, `/api/shipping/quote` | FreeOverAmount ⇒ ۰،infty BaseFee | Implemented | — | — |
| FR-SHP-004 | Missing | مرسوله و رهگیری | — | Shipment Entity با TrackId | Missing | GAP-SHIPMENT | Carrier خارجی |

---

## ۷. حسابداری (FR-FIN)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-FIN-001 | Existing | Chart of Accounts | `Account`, `AccountType` | حساب با کد، نام، نوع، والد | Implemented | — | — |
| FR-FIN-002 | Existing | سند دوطرفه | `JournalEntry`, `JournalLine`, `Post()` | Debit == Credit در Post | Implemented | — | — |
| FR-FIN-003 | Existing | تراز آزمایشی | `GetTrialBalanceEndpoint` | نمایش Debit/Credit بر حسب حساب | Implemented | — | — |
| FR-FIN-004 | Missing | فاکتور فروش و لینک سفارش | — | Invoice شماره، تاریخ، مبلغ، لینک Order | Missing | GAP-003 | Orders |
| FR-FIN-005 | Missing | بهای تمام‌شده (COGS) | — | Prosedure فاکتور ridge خرید | Missing | GAP-COGS | Inventory, Orders |
| DEC-FIN-001 | Proposed | سطح حسابداری | — | Operational vs Double Entry GL | Missing | DEC-FIN-001 | — |

---

## ۸. CMS و محتوا (FR-CMS)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-CMS-001 | Existing | ایجاد صفحه محتوایی | `ContentPage`, `CreatePageHandler` | Slug، Body، SEO، Placement | Implemented | — | — |
| FR-CMS-002 | Existing | انتشار/بایگانی | `ContentPage.Publish`, `ChangePageStatus` | Draft/Published/Archived | Implemented | — | — |
| FR-CMS-003 | Existing | خواندن عمومی | `GetPageEndpoint` (AllowAnonymous) | فقط Published نمایش داده شود | Implemented | — | — |
| DEC-CMS-001 | Proposed | Renderer Markdown/HTML امن | — | Sanitization Body | Missing | DEC-CMS-001 | XSS |

---

## ۹. تبلیغات (FR-ADV)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-ADV-001 | Existing | مدیریت کمپین | `Campaign`, `AdvertisingEndpoints` | Placement، تاریخ، اولویت، MaxImpressions/Clicks | Implemented | — | — |
| FR-ADV-002 | Existing | نمایش بنر در Placement | `GetPlacementAsync` | فقط فعال و منقضی‌نشده، capped | Implemented | — | — |

---

## ۱۰. تنظیمات سایت (FR-SIT)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-SIT-001 | Existing | تنظیمات عمومی سایت | `SiteSetting`, `SiteSettingsEndpoints` | نام، لوگو، متا، شبکه‌های اجتماعی، نگهداری | Implemented | — | — |

---

## ۱۱. هویت و دسترسی (FR-IDN)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-IDN-001 | Existing | ثبت‌نام و ورود | `AuthEndpoints` (Register, Login) | JWT + Refresh Token | Implemented | — | — |
| FR-IDN-002 | Existing | OTP | `RequestOtpAsync`, `VerifyOtpAsync` | ۶ رقمی، ۵ دقیقه، ۵ تلاش | Implemented | Provider SMS در Production | — |
| FR-IDN-003 | Existing | نقش و مجوز | `IdentityRegistration` (Policyها) | BackOffice, AdminOnly, Customer | Implemented | — | — |
| FR-IDN-004 | Existing | پروفایل و تغییر رمز | `UpdateProfileAsync`, `ChangePasswordAsync` | DisplayName، Password | Implemented | — | — |
| DEC-IDN-001 | Proposed | persist کردن توکن | — | localStorage vs فقط حافظه | Missing | DEC-IDN-001 | امنیت |

---

## ۱۲. تعامل و نظرات (FR-ENG)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-ENG-001 | Existing | علاقه‌مندی محصول | `CustomerFavorite` | ذخیره/حذف علاقه‌مندی | Implemented | — | — |
| FR-ENG-002 | Existing | نظر محصول و تایید | `ProductComment`, `Moderate` | ثبت نظر، IsApproved | Implemented | — | — |

---

## ۱۳. نیازمندی‌های غیرعملکردنی (NFR)

| شناسه | منبع |� بیان کوتاه | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|
| NFR-SEC-001 | Existing | JWT احراز هویت | Access Token ≤ ۱۵ دقیقه | Implemented | — | — |
| NFR-SEC-002 | Existing/Partial | JWT Signing Key Production | Secret خارجی، نه hardcoded | Partial (Development hardcoded) | GAP-SEC-KEY | — |
| NFR-SEC-003 | Existing | RBAC endpointهای Admin | [Authorize]("BackOffice") | Implemented | — | — |
| NFR-SEC-004 | Existing | IDOR در سفارشات | مشتری فقط سفارشات خود | Implemented | — | — |
| NFR-SEC-005 | Missing | Callback پرداخت محافظت شده | — | Missing | GAP-001 | — |
| NFR-SEC-006 | Unverified | لاگ بدون PII | Maske PII | Unverified | — | — |
| NFR-SEC-007 | Partial | Rate Limiting OTP | ۵ تلاش | Partial (فقط OTP، نه سطح API) | GAP-010 | — |
| NFR-SEC-008 | Existing | CORS محدود | Policy "WebApp" | Implemented | — | — |
| NFR-SEC-009 | Existing | پیچیدگی رمز عبور | ۸ کاراکتر، عدد، بزرگ، غیرالفانومریکی | Implemented | — | — |
| NFR-SEC-010 | Partial | Audit Trail حساس | جدول AuditLog | Partial (فقط Domain Event برای دو مورد) | GAP-011 | — |
| NFR-PERF-001 | Inferred | پاسخ جستجوی محصول < ۲ ثانیه | DEC-PERF-001 | Unverified | — | — |
| NFR-AVAIL-001 | Missing | SLA د Atéس پذیری | DEC-AVAIL-001 | Missing | — | — |
| NFR-LOC-001 | Existing | fa-IR/en RTL | StorefrontText | Implemented (partial) | — | — |

---

## ۱۴. قواعد کسب‌وکار (BR)

| شناسه | منبع | بیان کوتاه | مسیر فایل | وضعیت |
|---|---|---|---|---|
| BR-CAT-001 | Existing | قیمت Gram = PricePerKilogram / 1000 | `QuantityPricingPolicy.ByWeight` | Implemented |
| BR-CAT-002 | Existing | MinQty و Increment > ۰ | `QuantityPricingPolicy` ctor | Implemented |
| BR-CAT-003 | Existing | درصد تخفیف ۰-۱۰۰ | `QuantityDiscountTier` ctor | Implemented |
| BR-CAT-004 | Existing | Non-stackable override | `Product.CalculatePrice` | Implemented |
| BR-CAT-005 | Existing | Bundle حداقل یک آیتم | `Product.Create` ctor | Implemented |
| BR-CAT-006 | Existing | تگ max ۲۰، طول ۲-۶۴ | `Product.AddTag` | Implemented |
| BR-CAT-007 | Existing | Related max ۲۴، نه self | `Product.AddRelatedProduct` | Implemented |
| BR-CAT-008 | Existing | Archived Edit不可، Publish不可 | `EnsureEditable`, `Publish` | Implemented |
| BR-CRT-001 | Existing | سبد Min/Max/Increment | `CartLine.Set` | Implemented |
| BR-CRT-002 | Existing | Cart.Currency = "USD" | `Cart.Currency` | Implemented (تناقض با بازار ایران) |
| BR-ORD-001 | Existing | سفارش حداقل یک سطر | `Order.Confirm` | Implemented |
| BR-ORD-002 | Existing | محصول تکراری مجاز نیست | `Order.AddLine` | Implemented |
| BR-ORD-003 | Existing | DiscountPercent ۰-۱۰۰ | `Order.AddLine` | Implemented |
| BR-ORD-004 | Existing | Transition وضعیت مجاز | `Order.ChangeStatus` | Implemented |
| BR-ORD-005 | Existing | Confirm ⇒ PaymentChannelId | `CreateOrderValidator` | Implemented |
| BR-INV-001 | Existing | SignedQty ≠ ۰ | `StockLedgerEntry` ctor | Implemented |
| BR-INV-002 | Existing | receipt lines یکسانی Currency | `PurchaseReceipt.AddLine` | Implemented |
| BR-INV-003 | Existing | ReceivedAt ≥ PurchasedAt | `PurchaseReceipt.Receive` | Implemented |
| BR-ACC-001 | Existing | هر سطر Debit یا Credit، نه هر دو | `JournalEntry.AddLine` | Implemented |
| BR-ACC-002 | Existing | Post: Sum Debit == Sum Credit | `JournalEntry.Post` | Implemented |
| BR-ACC-003 | Existing | Post شده قابل تغییر نیست | `JournalEntry.AddLine` | Implemented |
| BR-PAY-001 | Existing | ChannelKind ∈ ۳ نوع | `PaymentChannelKind` | Implemented |
| BR-SHP-001 | Existing | Subtotal ≥ FreeOverAmount ⇒ Fee=۰ | `ShippingMethod.CalculateFee` | Implemented |
| BR-SHP-002 | Existing | Slot end > start | `DeliverySlot.Update` | Implemented |
| BR-IDN-001 | Existing | رمز ۸ کاراکتر+پیچیدگی | `IdentityRegistration` | Implemented |
| BR-IDN-002 | Existing | OTP ۶ رقمی/۵ دقیقه/۵ تلاش | `AuthEndpoints` | Implemented |
| BR-PAY-002 | Proposed | Idempotency Callback | — | Missing | GAP-001 |
| BR-INV-004 | Proposed | جلوگیری از overselling | — | Missing | GAP-002 |
| BR-FIN-001 | Proposed | لینک Order → Invoice → Journal | — | Missing | GAP-003 |
| BR-FIN-002 | Proposed | روش بهای تمام‌شده | — | Missing | DEC-FIN-002 |
| BR-RET-001 | Proposed | سیاست مرجوعی مواد غذایی | — | Missing | DEC-LEGAL-003 |
| BR-CUR-001 | Proposed | واحد پولی رسمی | — | Missing | GAP-006 |

---

## ۱۵. تصمیم‌های باز (DEC)

| شناسه | منبع |בעה | وضعیت |
|---|---|---|---|
| DEC-CUR-001 | Open-Questions Q-CUR-001 | واحد پولی (تومان/ریال) | باز |
| DEC-PAY-001 | Open-Questions Q-PAY-001 | درگاه پرداخت ایران | باز |
| DEC-INV-001 | Open-Questions Q-INV-001 | سیاست رزرو موجودی | باز |
| DEC-FIN-001 | Open-Questions Q-FIN-001 | سطح حسابداری | باز |
| DEC-LEGAL-001 | Open-Questions Q-FOOD-003 | قوانین تجارت الکترونیک/مواد غذایی | باز |
| DEC-CRT-001 | Open-Questions Q-WEIGHT-001 | Quantity سبد int vs decimal | باز |
| DEC-ORD-001 | Open-Questions — | بررسی موجودی قبل از Confirm | باز |
| DEC-ORD-002 | Open-Questions — | تایید پرداخت قبل از Confirm | باز |
| DEC-IDN-001 | Open-Questions Q-SEC-001 | persist توکن | باز |
| DEC-CMS-001 | Open-Questions — | Renderer Content | باز |

---

## ۱۶. خلاصه Coverage
- **Implemented**: ۶۳ نیازمندی/قاعده
- **Partially Implemented**: ۶ مورد (Cart Quantity int، Cart Currency USD، Accounting no Invoice Link، Inventory Adjustment API، SMS Provider Production, Audit Trail partial)
- **Missing**: ۲۵ مورد (Payment Transaction، Callback، Inventory Reservation، Invoice، POS، Real Weight، Refund، Backup، Rate Limiting API، SKU/Barcode/Expiry، و...)
- **Proposed (تصمیم باز)**: ۱۱ مورد (DEC-*)
- **Unverified**: ۳ مورد (Performance SLA، Logging PII، Production Migrations)
