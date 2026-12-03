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

### ۱۰.۴ اعتبارسنجی UI
- Frontend validation وجود دارد (فیلدهای requerده، Range).
- Backend validation با `ValidationEndpointFilter<TRequest>` و FluentValidation در همه Endpointهای Admin.
- Endpointهای Public (GET محصول، سبد) دارای validatorهای軽 می‌باشند.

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

## قرارداد بازپرداخت و کلید تکرار درخواست

### قرارداد مصوب
- هر `Idempotency-Key` در درخواست ایجاد بازپرداخت، در کل فروشگاه فقط به یک درخواست بازپرداخت تعلق دارد؛ کلید با گذشت زمان قابل استفادهٔ مجدد نیست.
- Endpoint بازپرداخت فقط پس از عبور از احراز هویت و بررسی دسترسی، replay را بررسی می‌کند. اگر سفارش، مبلغ مالیِ ثبت‌شده، ارز، و مقصدِ درخواستی با همان درخواست منطبق باشند، پاسخ همان شناسه و وضعیت جاری Refund را برمی‌گرداند و اثر مالی تازه‌ای ایجاد نمی‌کند.
- اگر همان کلید برای درخواست مالی متفاوت به کار رود، پاسخ `409 Conflict` با کد `idempotency.key_reused` است. بدنه فقط پیام عمومی و کد پایدار دارد و هیچ شناسه، سفارش، مبلغ، مقصد، reference یا جزئیات Refund قبلی را افشا نمی‌کند.
- تضمین replay حداقل ۲۴ ساعت است؛ این بازه مجوز استفادهٔ دوباره از کلید یا آزاد کردن مبلغ بازپرداخت `Requested` نیست. یک Refund معلق تا تعیین تکلیف همچنان سقف قابل‌بازپرداخت را رزرو می‌کند.
- این قرارداد فقط برای ایجاد بازپرداخت در Payments است. تصمیم D-36 و یکتایی کلید در عملیات دیگر کیف پول از این بند تغییر نمی‌کند.

### پوشش پیاده‌سازی پس از مرحلهٔ ۱ک
- `/api/payments/refunds` زیر سیاست `BackOffice` است و این احراز دسترسی پیش از اجرای handler برقرار می‌شود.
- Payments برای `IdempotencyKey` قید یکتای سراسری در جدول Refunds دارد. هر دو lookup پیش و پس از قفل سفارش، سفارش و مبلغ را با همان قاعدهٔ ثبت Refund (دو رقم اعشار، `AwayFromZero`) تطبیق می‌دهند؛ برای ردیف‌های جدید، مقصد درخواستی اولیه نیز از `RequestedDestination` تطبیق داده می‌شود. تعارض با `409 idempotency.key_reused` و پاسخ عمومی رد می‌شود.
- درخواست مستقیم ابتدا ردیف `Requested` را همراه با سفارش، پرداخت مبنا، مبلغ، ارز، گیرنده و مقصد اولیه commit می‌کند؛ فقط نتیجهٔ همان ثبت تازه، مجوز یک‌بارهٔ اقدام مالی پس از commit است. replay منطبق فقط وضعیت ذخیره‌شده را می‌خواند و هیچ اقدام مالی را آغاز نمی‌کند. `Requested` تا تعیین نتیجه سقف را رزرو می‌کند.
- در callback پرداخت تکراری، پرداخت دوم، Refund `Requested` و audit با معنای «درخواست بازپرداخت ثبت شد» در تراکنش متعلق به endpoint با هم commit می‌شوند. پرداخت دوم پیش از پرس‌وجوی سقف داخل همان تراکنش ذخیرهٔ موقت می‌شود تا محاسبه آن را ببیند؛ Refund به شناسهٔ همان پرداخت وصل می‌شود. کیف پول یا درگاه فقط پس از بازگشت موفق `CommitAsync` فراخوانی می‌شود؛ audit این مرحله ادعای برگشت وجه نیست.
- نتیجهٔ قطعی اقدام مالی پس از آن در تراکنش جداگانهٔ Payments ذخیره می‌شود. اگر پاسخ اقدام مالی یا commit نتیجه نامعلوم باشد، سامانه موفقیت اعلام نمی‌کند و Refund در وضعیت `Requested` باقی می‌ماند یا با replay فقط وضعیت پایدار فعلی را نشان می‌دهد؛ مبلغ آزاد نمی‌شود و replay اقدام مالی را تکرار نمی‌کند. این تغییر بازیابی خودکار ایجاد نمی‌کند.
- ستون‌های `RecipientId` و `RequestedDestination` در migration افزایشی Payments nullable هستند. برای Refundهای تاریخی مقدار حدسی backfill نمی‌شود؛ در نتیجه مقصد اولیه و گیرندهٔ بعضی ردیف‌های قدیمی قابل اثبات نیست. برای چنین replayهایی، مقایسهٔ مقصد به‌علت نبود snapshot تاریخی قابل انجام نیست و رفتار قبلیِ تطبیق سفارش و مبلغ حفظ می‌شود. ارز Refund از پرداخت مبنای ذخیره‌شده گرفته می‌شود؛ الزام ادعای ارز برای درخواست تازه در بند «واحد مالی درخواست بازپرداخت» اضافه شده است.

### سیاست اثبات اعتبار کیف پول پس از مرحلهٔ ۱ط
- replay یک Refund که از قبل در Payments ثبت شده، فقط شناسه و وضعیت ذخیره‌شدهٔ همان Refund را برمی‌گرداند؛ این مسیر هیچ اعتبار کیف پول یا اثر مالی دیگری ایجاد نمی‌کند. `Requested` معلق می‌ماند و مبلغش سقف بازپرداخت را رزرو می‌کند.
- گردش ازپیش‌موجود در Loyalty، حتی اگر مالک، مبلغ، نوع، reference و کلید آن با درخواست تازه یکسان باشند، مدرک تکمیل آن Refund نیست. `CreditRefundAsync` در این حالت خطای عمومی قابل‌شناسایی برای Payments می‌دهد، گردش تازه یا افزایش مانده ایجاد نمی‌کند و Refund تازه در `Requested` می‌ماند.
- اعتبار تازه فقط در اجرای اولیه‌ای ثبت می‌شود که برای کلید آن گردش قبلی وجود ندارد و اعتبار کیف پول با موفقیت commit می‌شود. این قاعده مجوز retry مالی پس از نتیجهٔ نامعلوم نیست؛ گردش‌های تاریخی و وضعیت Refundهای قبلی نیز اصلاح نمی‌شوند.
- کد فعلی منشأ یا شناسهٔ تعهد پایدار Payments را روی گردش Loyalty ثبت نمی‌کند. بنابراین این سیاست عمداً تطبیق موفق از روی گردش قدیمی را رد می‌کند؛ اتصال قابل‌اثبات یک گردش جدید به تعهد دقیق Payments نیازمند تغییر قرارداد و ذخیرهٔ هویت تعهد در هر دو مرز است.

### واحد مالی درخواست بازپرداخت
- برای Refund تازه، کلاینت باید `currency` را همراه `amount` بفرستد. این فیلد ادعای واحد ورودی اپراتور است، نه اختیار تعیین ارز؛ Payments آن را با واحد پرداخت موفقِ پایدار و واحد تمام پرداخت‌ها و Refundهای مؤثر در سقف تطبیق می‌دهد.
- درخواست تازهٔ بدون `currency` با `400 payment.refund_currency_required` رد می‌شود و ادعای ناسازگار با منبع با `409 payment.refund_currency_mismatch`. سابقهٔ پرداخت/بازپرداخت مختلط یا نامعلوم با `400 payment.refund_currency_unverifiable` متوقف می‌شود؛ هیچ مبلغی از محاسبه حذف یا تبدیل تاریخی نمی‌شود.
- replay یک Refund ثبت‌شده همچنان پیش از محاسبهٔ سقف فقط‌خواندنی است. درخواست قدیمی بدون `currency` فقط در صورتی replay می‌شود که کلید و سایر مشخصات ثبت‌شده منطبق باشند؛ واحد آن از روی مبلغ خام بازتفسیر نمی‌شود.
- پاسخ Refund و فهرست مدیریتی منبع حقیقت واحد هر ردیف هستند. UI مبلغ هر ردیف و پیام موفقیت را با `RefundResponse.currency` نمایش می‌دهد؛ `Requested` فقط «ثبت شد و در انتظار تطبیق است» معنا دارد.
- Loyalty فقط از `Refund.Currency` و `WalletAccount.Currency` واقعی تبدیل می‌کند. IRR↔TOM با نسبت ۱۰:۱ و بدون گردکردن انجام می‌شود؛ اگر مبلغ در دقت دو رقم اعشار مقصد جا نشود، گردش ساخته نمی‌شود و Refund در `Requested` باقی می‌ماند.

### مبلغ پرداخت آنلاین
- مرز Payments→Orders مقدار ارز خام ستون سفارش را می‌خواند؛ کد ناشناخته‌ای که converter نمایشی ممکن است IRR نشان دهد، برای شروع یا تسویهٔ مالی معتبر نیست.
- برای سفارش آنلاین، زوج پرداخت یک‌بار از مقدار و واحد پایدار سفارش ساخته می‌شود: TOM × 10 → IRR و IRR بدون تبدیل می‌ماند. همان مبلغ و `IRR` به `gateway.Start` و `PaymentTransaction` می‌رسند. اگر مقدار از ظرفیت `decimal(18,2)` یا دقت دو اعشار خارج باشد، PSP فراخوانی نمی‌شود.
- callback پرداخت تکراری و verification worker هر دو پرداخت دوم و Refund `Requested` را در تراکنش Payments ثبت می‌کنند؛ اقدام کیف پول/درگاه فقط پس از commit موفق اجرا می‌شود. worker نتیجهٔ بررسی را با همان مبلغ PaymentTransaction به `VerifyAsync` می‌دهد و Refund به همان PaymentTransaction دوم متصل است. auditِ `refund-not-registered` یعنی نیاز به تطبیق و هرگز ادعای برگشت وجه نیست.

---
