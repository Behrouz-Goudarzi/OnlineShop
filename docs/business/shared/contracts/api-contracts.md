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

---
