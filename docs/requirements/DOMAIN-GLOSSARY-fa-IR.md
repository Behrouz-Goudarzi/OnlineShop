# DOMAIN-GLOSSARY-fa-IR.md

> واژه‌نامه دامنه و کلمات تخصصی پروژه OnlineShop (فروشگاه اینترنتی مواد غذایی)  
> وضعیت: Draft — ۱۴۰۵/۰۸/۰۱  
> هدف: تفکیک مفاهیم مشابه و تعریف دقیق برای جلوگیری از ابهام در س�rs.

---

## ۱. commodity categories (دسته‌بندی‌های کالا)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **Product** (محصول) | یک Aggregate در سرویس Catalog که دارای نام، توضیح، قیمت، واحد فروش، دسته‌بندی و وضعیت است. | متفاوت از `Variant` (چون در پروژه فعلی Variant به عنوان Entity جداگانه وجود ندارد؛ советский)، متفاوت از `SKU` (چون SKU فعلاً تعریف نشده است). |
| **Category** (دسته‌بندی) | گره شجره‌ای در kataloگ با نام، slug، آیکون، تصویر، والد (ParentId) و ترتیب نمایش. | متفاوت از `Placement` در Content (placement決定 می‌کند چه صفحه‌ای محتوای کجا نمایش داده شود، نه دسته‌بندی کالا). |
| **Bundle** (پکیج) | نوع فروش (SalesUnit) که چندین محصول را با مقدار مشخص ترکیب می‌کند و قیمت کل پکیج دارد. | متفاوت از `Package` (بسته‌بندی-one unit) که SalesUnit جداگانه است. |
| **BundleItem** (آیتم پکیج) |Referanse به محصول داخلی با مقدار. | جزیی از Aggregate Product، نه محصول مستقل قابل جداگانه خرید. |
| **SKU** (شناسه انبار یکتا) | شناسه یکتای کالا برای پیگیری انبارداری. | **در پروژه فعلی تعریف نشده است** (GAP-012). |
| **Barcode** (بارکد) | کدخوانی کالا. | **در پروژه فعلی تعریف نشده است** (GAP-012). |

---

## ۲. oneity and price (واحد و قیمت)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **SalesUnit** (واحد فروش) | Enumeration در Catalog: Gram (گرم)، Piece (عدد)، Package (بسته)، Bundle (پکیج). | تفاوت با `Unit of Measure` در 한�lie دیگر؛ در پروژه فقط ۴ مقدار固定 است. |
| **Gram** | واحد فروش وزنی؛ قیمت محاسبه بر اساس PricePerGram (PricePerKilogram ÷ 1000). | تفاوت با Kilogram (که در UI نمایش داده می‌شود، اما در DB به grams ذخیره می‌شود). |
| **Piece** | واحد فروش تعدادی؛ قیمت هر عدد. | تفاوت با Bundle (بسته ترکیبی چند محصول). |
| **Package** | واحد فروش بسته‌بندی‌شده؛ قیمت هر بسته. | تفاوت با Bundle (که شامل multiple محصول مختلف است). |
| **PricePerUnit** | قیمت پایه برای هر واحد فروش (برای Gram، قیمت هر گرم). | متفاوت از `UnitPrice` در OrderLine (قیمت لحظه‌ای سطر سفارش که شامل تخفیف سnapshot است). |
| **MinimumOrderQuantity** | حداقل مقدار قابل سفارش برای محصول. | متفاوت از Quantity در سبد (quantitety در سبد می‌تواند بزرگتر یا برابر این مقدار باشد). |
| **OrderIncrement** | گام افزایش مقدار سفارش. | برای Gram معمولاً ۱۰۰ گرم؛ برای Piece ۱ عدد. |
| **QuantityDiscountTier** | سطح تخفیف بر اساس مقدار (MinimumQuantity و درصد). | متفاوت از `DiscountPolicy` (که التاريخچه(start/end) و اولویت دارد). |
| **DiscountPolicy** | سياسة تخفیف محصول (General/Campaign/Seasonal، نوع درصدی یا ثابت، تاریخ، اولویت، stackable). | متفاوت از کد تخفیف (Coupon) که **در پروژه وجود ندارد**. |
| **PriceHistory** | ثبت تاریخی هر تغییر قیمت با Reason. |週刊йاری، نه جزیی از خطی قیمت فعلی (PricePerUnit در Policy همیشه آخرین است). |

---

## ۳. cart and order (سبد و سفارش)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **Cart** (سبد خرید) | Aggregate موقت ذخیره اقلام انتخاب‌شده قبل از ثبت سفارش؛ currency hardcoded "USD". | متفاوت از `Order` (سبد هنوز سفارش نهایی نشده؛ سفارش نهایی و perpetuity است). |
| **CartLine** (سطر سبد) | یک محصول در سبد با مقدار (int)، قیمت واحد و تخفیف درصدی. | تفاوت از `OrderLine` (سبد قابل تغییر است؛ سطر سفارش پس از Confirm فقط قابل تغییر در حالات محدود است). |
| **Order** (سفارش) | Aggregate نهایی با وضعیت (Draft/Confirmed/Processing/Shipped/Delivered/Cancelled)، مشتری، سطرها و جمع کل. | متفاوت از `Invoice` (فاکتور که **در پروژه وجود ندارد**). |
| **OrderLine** (سطر سفارش) | محصول، نام، قیمت واحد، مقدار (decimal) و تخفیف درصدی در سفارش. | تفاوت از `PurchaseReceiptLine` (క späteren در انبار خرید از تأمین‌کننده، نه فروش به مشتری). |
| **OrderStatus** (وضعیت سفارش) | Draft→Confirmed→Processing→Shipped→Delivered؛ Cancelled از Confirmed/Processing. | متفاوت از `PaymentStatus` (چون Transaction پرداخت وجود ندارد، وضعیت پرداخت جداگانه تعریف نشده است). |
| **Customer** (مشتری) | کاربر ثبت‌شده با نقش Customer؛ می‌تواند سفارش ثبت کند. | متفاوت از `Guest` (مهمان که CustomerId nullable است و نام مشروحة ثبت می‌کند). |
| **ShippingFee** |هزینه ارسال ذخیره شده در سفارش. | متفاوت از ShippingQuote (قیمت پیشنهادی ارسال قبل از ثبت سفارش). |

---

## ۴. payment and money (پرداخت و پول)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **PaymentChannel** (کانال پرداخت) | روش پرداخت: OnlineGateway، PosCash، PosWelfare. | متفاوت از `PaymentTransaction` (تراکنش thực tế که **در پروژه وجود ندارد**). |
| **PaymentTransaction** | ثبت تراکنش پرداخت (مبلغ، وضعیت، شناسه درگاه، زمان). | **مفقود** (GAP-001). |
| **Money** | Amount + Currency ISO4217 (۳ کاراکتر، ۴ رقم اعشار). | استفاده شده در Inventory PurchaseReceiptLine، نه در Catalog Price (که decimal است). |
| **Currency** | واحد پולי (تومان، ریال، USD، ...). | فعلاً مختلط است ("تومان" در پاسخ عمومی، "USD" در Cart/ادمین). |

---

## ۵. inventory (انبار)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **StockLocation** (محل نگهداری انبار) | مکان نگهداری کالا (فروشخانه/منزل/انبار). | متفاوت از `ShippingZone` (منطقه تحویل برای ارسال). |
| **StockLedgerEntry** (سطر دفتر حقوق انبار) | ثبت Immutable ورودی/خروجی کالا با SignedQuantity. | متفاوت از `InventoryBalance` (مجموع Ledgerها؛ جدول مستقل Balance در پروژه وجود ندارد). |
| **StockMovementKind** (نوع حرکت انبار) | PurchaseReceipt، RetailSale، TransferOut، TransferIn، Adjustment. | RetailSale تعریف شده اما workflow فروش حضوری **مفقود** است (GAP-004). |
| **PurchaseReceipt** (رسید خرید) | سند خرید از تأمین‌کننده (Draft/Received/Cancelled). | متفاوت از `Invoice` فروش به مشتری (فاکتور **مفقود**). |
| **PurchaseReceiptLine** | سطر رسید (محصول، مقدار، هزینه واحد، ارز). | متفاوت از `OrderLine` (فروش به مشتری). |
| **Supplier** (تغذیه‌کننده/تأمین‌کننده) |我问ére supplying کالا. | متفاوت از `Customer` (خریدار). |
| **InventoryQuantity** | مقدار در واحد پایه (piece یا gram). | متفاوت از `WeightQuantity` در Catalog (که فقط grams است). |
| **Reservation** (رزرو موجودی) |إبقاء کالا برای سفارش. | **مفقود** (GAP-002). |

---

## ۶. accounting (حسابداری)

| اصطلاح | تعریف کفو | تمایز با مفاهیم مشابه |
|---|---|---|
| **Account** (حساب) | حساب که کد، نام، نوع و والد ( hiérarchie ) دارد. | متفاوت از `Customer` یا `Supplier` (که Entities جداگانه در سرویس‌های خودشان هستند). |
| **JournalEntry** (سند روزنامه) | سند doublet-entry با تاریخ، توضیح و وضعیت (Draft/Posted). | متفاوت از `Invoice` (فاکتور که **مفقود** است). |
| **JournalLine** (سطر سند) | Debit یا Credit به یک حساب. | هر سطر باید دقیقاً یکی از Debit یا Credit داشته باشد، نه هر دو و نه هیچ‌کدام. |
| **Trial Balance** (تراز آزمایشی) | گزارش соби Debit/Credit به حساب. | گزارش عملیاتی، نه Financial Statement نهایی. |
| **COGS** (بهای تمام‌شده کالای فروش‌رفته) | هزینه خرید کالاهایی که فروش یافته‌اند. | **روانشدهن definiert نشده است** (GAP-COGS). |

---

## ۷. identity and access (هویت و دسترسی)

| اصطلاح | تعریف کfo | تمایز با مفاهیم مشابه |
|---|---|---|
| **ApplicationUser** | کاربر ASP.NET Core Identity با DisplayName و IsActive. | متفاوت از `CustomerRow` در BackOfficeDemoStore (ist نمایشی). |
| **Role** (نقش) | Customer، BackOffice، Admin. | متفاوت از `Policy` (بردار�ه‌ای که دسترسی endpoint را محدود می‌کند). |
| **Policy** (سیاست دسترسی) | BackOffice (Admin/BackOffice)، AdminOnly، Customer، CustomerOrBackOffice. | تعریف شده در `IdentityRegistration.AddAuthorization`. |
| **JWT** (JSON Web Token) | توکن دسترسی کوتاه‌مدت (۱۵ دقیقه) با امضای HMAC-SHA256. | متفاوت از Refresh Token (۱۴ روز، hash شده در DB). |
| **Refresh Token** | توکن برای به‌روزرسانی Access Token بدون ورود مجدد. | ذخیره شده به صورت Hash (SHA256) در دیتابیس Identity. |
| **OTP** (کد یک‌بارمصرف) | کد ۶ رقمی برای ورود، ۵ دقیقه اعتبار، ۵ تلاش مجاز. | در Development نمایش داده می‌شود؛ در Production نیاز به SMS Provider دارد (GAP-007). |

---

## ۸. shipping (حمل‌ونقل)

| اصطلاح | تعریف کfo | تمایز با مفاهیم مشابه |
|---|---|---|
| **ShippingMethod** (روش ارسال) | Courier / Post / Pickup با هزینه پایه و روز تخمینی. | متفاوت از `Carrier` (شرکت حمل که **در پروژه تعریف نشده است**). |
| **ShippingZone** (منطقه ارسال) | استان/شهر برای محاسبه هزینه و Capability. | متفاوت از `StockLocation` (محل نگهداری انبار). |
| **DeliverySlot** (بازه تحویل) | روز، ساعت شروع/پایان و ظرفیت. | متفاوت از ShippingMethod (روش، نه زمان). |
| **Shipment** (مرسوله) | ثبت ارسال با TrackId. | **مفقود** (فقط ShippingFee در Order ذخیره می‌شود، Entity Shipment وجود ندارد). |

---

## ۹. content and advertising (محتوای و تبلیغات)

| اصطلاح | تعریف کfo | تمایز با مفاهیم مشابه |
|---|---|---|
| **ContentPage** | صفحه CMS با slug، بدنه، SEO، Placement (Home/Product/About/Contact/FAQ/Policies/Shipping). | متفاوت از `ProductDetails` (صفحه محصول در Catalog). |
| **PagePlacement** | جایگاه نمایش صفحه (Home، Product، About و...). | متفاوت از `Advertising.Placement` (Home/Product/ContentPage برای بنر). |
| **Campaign** (کمپین تبلیغاتی) | بنر با تاریخ شروع/پایان، اولویت، حداکثر نمایش/کلیک. | متفاوت از `DiscountPolicy` (تخفیف قیمت، نه نمایش بنر). |
| **AdvertisingPolicy** | политика singleton تبلیغات (MaxAdsPerPlacement، FrequencyCapHours). | تنظیم سیستم، نه 캠پین فردی. |

---

## ۱۰. pricing currency contradictions (تناقضات واحد پول)

| اصطلاح | وضعیت فعلی | مشکل |
|---|---|---|
| Cart.Currency | `"USD"` hardcoded | بازار ایران از تومان/ریال استفاده می‌کند. |
| GetProducts public response | `"تومان"` | متن ثابت در Antwort، بدون فیلد Currency_real. |
| GetProducts admin response | `"USD"` | تناقض با پاسخ عمومی. |
| OrderReceipt.Currency | `"USD"` پیش‌فرض | باید تعین شهرد durch DEC-CUR-001. |

---

## ۱۱. abbreviations

| مخفف | معنی کامل |
|---|---|
| API | Application Programming Interface |
| CQRS | Command Query Responsibility Segregation |
| DDD | Domain-Driven Design |
| DTO | Data Transfer Object |
| EF | Entity Framework |
| OTP | One-Time Password |
| JWT | JSON Web Token |
| RBAC | Role-Based Access Control |
| COGS | Cost of Goods Sold |
| RPO | Recovery Point Objective |
| RTO | Recovery Time Objective |
| SLA | Service Level Agreement |
| PII | Personally Identifiable Information |
| POS | Point of Sale (فروش حضوری/صندوق) |
| SKU | Stock Keeping Unit |
| UI | User Interface |
| UX | User Experience |
| WASM | WebAssembly |
| PWA | Progressive Web App |
| NFR | Non-Functional Requirement |
| FR | Functional Requirement |
| BR | Business Rule |
| GAP | Gap Analysis (شکاف) |
| DEC | Decision (تصمیم باز) |
| RISK | Risk (ریسک) |
