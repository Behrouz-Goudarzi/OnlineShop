# FEATURE-CHECKLIST

فهرست قابلیت‌های ادمین بر پایهٔ مسیرهای واقعی API در `Presentations/Api` و سرویس‌ها.
`Blazor parity` یعنی صفحه/کلاینت فعلی Blazor آن عملیات را استفاده می‌کند.
`React status` فقط پس از تأیید همان دسته به‌روزرسانی می‌شود. دسته‌های ۰ تا ۸ پیاده‌سازی و با typecheck، تست‌های Vitest و بیلد تولیدی تأیید شده‌اند.

Status meanings: `pending`, `in-progress`, `implemented`, `unavailable`, `blocked`.

| API action | Method/path | API policy | Blazor parity | React status | Batch |
| --- | --- | --- | --- | --- | --- |
| ورود پنل | POST `/api/auth/login/backoffice` | Anonymous + rate limit | بله | implemented | 0 |
| درخواست OTP | POST `/api/auth/otp/request` | Anonymous + rate limit | بله | implemented | 0 |
| تأیید OTP پنل | POST `/api/auth/otp/verify/backoffice` | Anonymous + rate limit | بله | implemented | 0 |
| تازه‌سازی نشست | POST `/api/auth/refresh` | Anonymous + rate limit | بله | implemented | 0 |
| خروج | POST `/api/auth/logout` | Anonymous + rate limit | بله | implemented | 0 |
| کاربر جاری | GET `/api/auth/me` | Authenticated | بله | implemented | 0 |
| ویرایش پروفایل | PUT `/api/auth/me` | Authenticated | بله | implemented | 0 |
| تغییر رمز | POST `/api/auth/change-password` | Authenticated | بله | implemented | 0 |
| فهرست کاربران ماسک‌شده | GET `/api/admin/customers` | BackOffice | خیر | implemented | 9 |
| جزئیات ماسک‌شدهٔ مشتری | GET `/api/admin/customers/{userId}` | BackOffice | خیر | implemented | 9 |
| آشکارسازی حسابرسی‌شدهٔ اطلاعات | POST `/api/admin/customers/{userId}/reveal` | AdminOnly | خیر | implemented | 9 |
| خروجی دادهٔ مشتری | GET `/api/admin/customers/{userId}/export` | AdminOnly | خیر | implemented | 9 |
| ناشناس‌سازی مشتری | POST `/api/admin/customers/{userId}/anonymize` | AdminOnly + Idempotency-Key | خیر | implemented | 9 |
| نشست مشاهدهٔ فقط‌خواندنی مشتری | POST `/api/admin/impersonate/{userId}` | AdminOnly | خیر | implemented | 9 |
| محصولات ادمین | GET `/api/admin/catalog/products` | BackOffice | بله | implemented | 1 |
| یک محصول ادمین | GET `/api/admin/catalog/products/{id}` | BackOffice | بله | implemented | 1 |
| ساخت محصول | POST `/api/catalog/products` | BackOffice | بله | implemented | 1 |
| ویرایش جزئیات محصول | PUT `/api/catalog/products/{id}` | BackOffice | خیر | implemented | 1 |
| ویرایش اتمیک ادمین | PUT `/api/catalog/products/{id}/admin` | BackOffice | بله | implemented | 1 |
| تغییر قیمت | PATCH `/api/catalog/products/{id}/price` | BackOffice | خیر | implemented | 1 |
| سیاست وزن/تعداد | PUT `/api/catalog/products/{id}/weight-quantity-policy` | BackOffice | خیر | implemented | 1 |
| تغییر دسته | PUT `/api/catalog/products/{id}/category` | BackOffice | خیر | implemented | 1 |
| افزودن تصویر | POST `/api/catalog/products/{id}/images` | BackOffice | بله | implemented | 1 |
| تصویر پیش‌فرض | PUT `/api/catalog/products/{id}/images/{imageId}/default` | BackOffice | بله | implemented | 1 |
| حذف تصویر | DELETE `/api/catalog/products/{id}/images/{imageId}` | BackOffice | بله | implemented | 1 |
| افزودن تخفیف | POST `/api/catalog/products/{id}/discount-policies` | BackOffice | بله | implemented | 1 |
| حذف تخفیف | DELETE `/api/catalog/products/{id}/discount-policies/{policyId}` | BackOffice | بله | implemented | 1 |
| پله‌های تخفیف | PUT `/api/catalog/products/{id}/quantity-discounts` | BackOffice | خیر | implemented | 1 |
| افزودن بسته | POST `/api/catalog/products/{id}/bundle-items` | BackOffice | بله | implemented | 1 |
| برچسب‌ها | PUT `/api/catalog/products/{id}/tags` | BackOffice | بله | implemented | 1 |
| محصول مرتبط | POST `/api/catalog/products/{id}/related-products` | BackOffice | بله | implemented | 1 |
| حذف مرتبط | DELETE `/api/catalog/products/{id}/related-products/{relatedId}` | BackOffice | بله | implemented | 1 |
| انتشار محصول | POST `/api/catalog/products/{id}/publish` | BackOffice | بله | implemented | 1 |
| آرشیو محصول | POST `/api/catalog/products/{id}/archive` | BackOffice | بله | implemented | 1 |
| دسته‌های ادمین | GET `/api/admin/catalog/categories` | BackOffice | بله | implemented | 1 |
| ساخت دسته | POST `/api/catalog/categories` | BackOffice | بله | implemented | 1 |
| ویرایش دسته | PUT `/api/catalog/categories/{id}` | BackOffice | بله | implemented | 1 |
| آپلود تصویر | POST `/api/admin/uploads/images` | BackOffice + uploads | بله | implemented | 1 |
| آپلود رسانه/صدا | POST `/api/admin/uploads/media` | BackOffice + uploads | بله | implemented | 5 |
| سفارش‌ها | GET `/api/orders` | CustomerOrBackOffice | بله | implemented | 2 |
| ساخت سفارش | POST `/api/orders` | CustomerOrBackOffice | بله | implemented | 2 |
| تغییر وضعیت سفارش | PUT `/api/orders/{id}/status` | BackOffice | بله | implemented | 2 |
| محل‌های انبار | GET `/api/inventory/locations` | Warehouse | بله | implemented | 3 |
| ساخت محل | POST `/api/inventory/locations` | Warehouse | بله | implemented | 3 |
| تأمین‌کنندگان | GET `/api/inventory/suppliers` | Warehouse | بله | implemented | 3 |
| ساخت تأمین‌کننده | POST `/api/inventory/suppliers` | Warehouse | بله | implemented | 3 |
| موجودی | GET `/api/inventory/balances` | Warehouse | بله | implemented | 3 |
| دفتر انبار | GET `/api/inventory/ledger` | Warehouse | بله | implemented | 3 |
| دسترس‌پذیری | GET `/api/inventory/availability` | Warehouse | بله | implemented | 3 |
| اصلاح موجودی | POST `/api/inventory/adjustments` | Warehouse | بله | implemented | 3 |
| رسیدهای خرید | GET `/api/inventory/purchase-receipts` | Warehouse | بله | implemented | 3 |
| ساخت رسید | POST `/api/inventory/purchase-receipts` | Warehouse | بله | implemented | 3 |
| افزودن ردیف رسید | POST `/api/inventory/purchase-receipts/{id}/lines` | Warehouse | بله | implemented | 3 |
| دریافت رسید | POST `/api/inventory/purchase-receipts/{id}/receive` | Warehouse | بله | implemented | 3 |
| لغو رسید | POST `/api/inventory/purchase-receipts/{id}/cancel` | Warehouse | بله | implemented | 3 |
| حساب‌ها | GET `/api/accounting/accounts` | BackOffice | بله | implemented | 4 |
| ساخت حساب | POST `/api/accounting/accounts` | BackOffice | بله | implemented | 4 |
| سند حسابداری | POST `/api/accounting/journal-entries` | BackOffice | بله | implemented | 4 |
| تراز آزمایشی | GET `/api/accounting/trial-balance` | BackOffice | بله | implemented | 4 |
| کانال‌های پرداخت | GET `/api/payments/channels` | BackOffice | جزئی | implemented | 4 |
| ساخت کانال پرداخت | POST `/api/payments/channels` | BackOffice | بله | implemented | 4 |
| صفحات محتوا | GET `/api/admin/content/pages` | BackOffice | بله | implemented | 5 |
| ساخت صفحه | POST `/api/admin/content/pages` | BackOffice | بله | implemented | 5 |
| ویرایش صفحه | PUT `/api/admin/content/pages/{id}` | BackOffice | بله | implemented | 5 |
| انتشار صفحه | POST `/api/admin/content/pages/{id}/publish` | BackOffice | بله | implemented | 5 |
| لغو انتشار صفحه | POST `/api/admin/content/pages/{id}/unpublish` | BackOffice | خیر | implemented | 5 |
| آرشیو صفحه | POST `/api/admin/content/pages/{id}/archive` | BackOffice | خیر | implemented | 5 |
| استوری‌ها | GET `/api/admin/stories` | BackOffice | بله | implemented | 5 |
| ساخت استوری | POST `/api/admin/stories` | BackOffice | بله | implemented | 5 |
| ویرایش استوری | PUT `/api/admin/stories/{id}` | BackOffice | بله | implemented | 5 |
| انتشار استوری | POST `/api/admin/stories/{id}/publish` | BackOffice | بله | implemented | 5 |
| آرشیو استوری | POST `/api/admin/stories/{id}/archive` | BackOffice | بله | implemented | 5 |
| نظرات | GET `/api/admin/comments` | BackOffice | بله | implemented | 5 |
| مدیریت نظر | PUT `/api/admin/comments/{id}` | BackOffice | بله | implemented | 5 |
| پیام‌های تماس | GET `/api/admin/contact/messages` | BackOffice | بله | implemented | 5 |
| رسیدگی به پیام | PUT `/api/admin/contact/messages/{id}` | BackOffice | بله | implemented | 5 |
| کمپین‌ها | GET `/api/admin/advertising/campaigns` | BackOffice | بله | implemented | 6 |
| ساخت کمپین | POST `/api/admin/advertising/campaigns` | BackOffice | بله | implemented | 6 |
| ویرایش کمپین | PUT `/api/admin/advertising/campaigns/{id}` | BackOffice | بله | implemented | 6 |
| فعال‌سازی کمپین | POST `/api/admin/advertising/campaigns/{id}/activate` | BackOffice | بله | implemented | 6 |
| توقف کمپین | POST `/api/admin/advertising/campaigns/{id}/pause` | BackOffice | بله | implemented | 6 |
| آرشیو کمپین | POST `/api/admin/advertising/campaigns/{id}/archive` | BackOffice | بله | implemented | 6 |
| سیاست تبلیغ | GET `/api/admin/advertising/policy` | BackOffice | بله | implemented | 6 |
| ذخیرهٔ سیاست تبلیغ | PUT `/api/admin/advertising/policy` | BackOffice | بله | implemented | 6 |
| تنظیمات سایت | GET `/api/admin/site-settings` | BackOffice | بله | implemented | 6 |
| ذخیرهٔ تنظیمات | PUT `/api/admin/site-settings` | AdminOnly | بله | implemented | 6 |
| روش‌های ارسال | GET `/api/admin/shipping/methods` | BackOffice | بله | implemented | 7 |
| ساخت روش ارسال | POST `/api/admin/shipping/methods` | BackOffice | بله | implemented | 7 |
| ویرایش روش ارسال | PUT `/api/admin/shipping/methods/{id}` | BackOffice | بله | implemented | 7 |
| حذف روش ارسال | DELETE `/api/admin/shipping/methods/{id}` | BackOffice | بله | implemented | 7 |
| فعال‌سازی روش ارسال | POST `/api/admin/shipping/methods/{id}/activate` | BackOffice | بله | implemented | 7 |
| غیرفعال‌سازی روش ارسال | POST `/api/admin/shipping/methods/{id}/deactivate` | BackOffice | بله | implemented | 7 |
| مناطق ارسال | GET `/api/admin/shipping/zones` | BackOffice | بله | implemented | 7 |
| ساخت منطقه | POST `/api/admin/shipping/zones` | BackOffice | بله | implemented | 7 |
| ویرایش منطقه | PUT `/api/admin/shipping/zones/{id}` | BackOffice | بله | implemented | 7 |
| حذف منطقه | DELETE `/api/admin/shipping/zones/{id}` | BackOffice | بله | implemented | 7 |
| فعال‌سازی منطقه | POST `/api/admin/shipping/zones/{id}/activate` | BackOffice | بله | implemented | 7 |
| غیرفعال‌سازی منطقه | POST `/api/admin/shipping/zones/{id}/deactivate` | BackOffice | بله | implemented | 7 |
| روش‌های منطقه | GET `/api/admin/shipping/zones/{id}/methods` | BackOffice | بله | implemented | 7 |
| ذخیرهٔ روش‌های منطقه | PUT `/api/admin/shipping/zones/{id}/methods` | BackOffice | بله | implemented | 7 |
| بازه‌های تحویل | GET `/api/admin/shipping/slots` | BackOffice | بله | implemented | 7 |
| ساخت بازه | POST `/api/admin/shipping/slots` | BackOffice | بله | implemented | 7 |
| ویرایش بازه | PUT `/api/admin/shipping/slots/{id}` | BackOffice | بله | implemented | 7 |
| حذف بازه | DELETE `/api/admin/shipping/slots/{id}` | BackOffice | بله | implemented | 7 |
| فعال‌سازی بازه | POST `/api/admin/shipping/slots/{id}/activate` | BackOffice | بله | implemented | 7 |
| غیرفعال‌سازی بازه | POST `/api/admin/shipping/slots/{id}/deactivate` | BackOffice | بله | implemented | 7 |
| فهرست کارت‌های هدیه | GET `/api/admin/gift-cards` | BackOffice | خیر | implemented | 9 |
| صدور کارت هدیه | POST `/api/admin/gift-cards` | BackOffice | خیر | implemented | 9 |
| فعال/غیرفعال‌سازی کارت هدیه | POST `/api/admin/gift-cards/{id}/enable|disable` | BackOffice | خیر | implemented | 9 |
| مشاهدهٔ کیف پول مشتری | GET `/api/admin/wallets/{userId}` | BackOffice | خیر | implemented | 9 |
| افزایش/کاهش دستی کیف پول | POST `/api/admin/wallets/{userId}/credit|debit` | BackOffice + Idempotency-Key | خیر | implemented | 9 |
| مشاهدهٔ امتیاز مشتری | GET `/api/admin/loyalty/{userId}` | BackOffice | خیر | implemented | 9 |
| اصلاح امتیاز مشتری | POST `/api/admin/loyalty/{userId}/adjust` | BackOffice | خیر | implemented | 9 |
| گزارش معرفی دوستان | GET `/api/admin/referrals` | BackOffice | خیر | implemented | 9 |
| فهرست سبدهای رهاشده | GET `/api/admin/abandoned-carts` | BackOffice | خیر | implemented | 9 |
| گزارش سبدهای رهاشده | GET `/api/admin/abandoned-carts/report` | BackOffice | خیر | implemented | 9 |
| یادآوری سبد | POST `/api/admin/abandoned-carts/{id}/remind` | BackOffice | خیر | implemented | 9 |

## یادداشت‌های دستهٔ ۲ (سفارش‌ها و کاربران)

- `GET /api/orders` فقط `page` و `pageSize` می‌گیرد؛ جست‌وجو و فیلتر وضعیت در React روی ردیف‌های همان صفحه اعمال می‌شود و این محدودیت در UI نوشته شده است.
- `GET /api/payments/channels` در دستهٔ ۲ برای انتخاب کانال پرداخت در فرم سفارش استفاده می‌شود؛ صفحهٔ کامل پرداخت‌ها در دستهٔ ۴ اضافه می‌شود.
- `POST /api/orders` هدر `Idempotency-Key` را الزامی می‌کند؛ فرم سفارش یک کلید پایدار برای هر تلاش می‌سازد و تا پایان درخواست، ارسال دوباره را مسدود می‌کند.
- `PUT /api/orders/{id}/status` فقط گذارهای مجاز دامنه را پیشنهاد می‌دهد (`PendingPayment → Cancelled/Canceled`، `Paid → Processing/Cancelled/Canceled/Refunded`، `Processing → Shipped/Cancelled`، `Shipped → Delivered`).
- فهرست مدیریتی از endpoint حریم خصوصی `/api/admin/customers` استفاده می‌کند؛ ایمیل، تلفن و نشانی‌ها پیش‌فرض ماسک‌اند. اطلاعات کامل، خروجی و ناشناس‌سازی فقط برای Admin فعال است و عملیات حساس در API حسابرسی می‌شود. `GET /api/users` برای سازگاری API قدیمی باقی مانده و صفحهٔ React از آن استفاده نمی‌کند.
- صفحهٔ وفاداری پنج جریان واقعی API را پوشش می‌دهد: گردش و اصلاح کیف پول، صدور و وضعیت کارت هدیه، امتیاز و سطح مشتری، گزارش معرفی، و گزارش یا یادآوری سبد رهاشده. رابط کاربری دادهٔ نمونه تولید نمی‌کند.
- مشاهدهٔ نمایشی مشتری از API مخصوص Admin توکن کوتاه‌مدت بدون refresh می‌گیرد. رابط کاربری نشست مدیر را فقط در حافظه نگه می‌دارد، حالت فقط‌خواندنی و راه بازگشت دارد و API همچنان درخواست‌های تغییردهنده را رد می‌کند.

## یادداشت‌های دستهٔ ۵ تا ۸

- صفحه‌ها و استوری‌ها: ویرایشگر با پیش‌نمایش Markdown امن (react-markdown به‌همراه rehype-sanitize؛ HTML خام و لینک javascript: رندر نمی‌شود)، آپلود کاور/رسانه/موسیقی و چیدمان ترتیبی فریم‌ها. انتشار استوری بدون دست‌کم یک فریم رسانه‌دار و یک محصول پیشنهادی مسدود می‌شود.
- نظرات و پیام‌ها: تأیید/رد نظر و تغییر وضعیت رسیدگی پیام با تأیید صریح و به‌روزرسانی همان ردیف.
- تبلیغات: انتخاب هدف وابسته به جایگاه (صفحهٔ اصلی/محصول/صفحهٔ محتوا)، اعتبارسنجی http(s) برای نشانی مقصد، و ویرایش سیاست نمایش.
- تنظیمات سایت: همهٔ فیلدهای بازگشتی حفظ و ارسال می‌شوند؛ ذخیره فقط برای نقش Admin فعال است (API با AdminOnly محافظت می‌شود) و متن اسکریپت‌ها فقط به‌عنوان متن نمایش داده می‌شود.
- ارسال: روش‌ها، مناطق، بازه‌های تحویل با ظرفیت و ماتریس منطقه–روش. ذخیرهٔ ماتریس کل فهرست روش‌های منطقه را با شناسه‌های انتخاب‌شده جایگزین می‌کند؛ ساعت‌ها بدون جابه‌جایی منطقهٔ زمانی به HH:mm:ss تبدیل می‌شوند.
- گزارش‌ها و نمای کلی: فقط از دادهٔ واقعی GET /api/orders و کاتالوگ؛ پنجرهٔ نمونه (تا ۵۰۰ سفارش آخر) در UI صریح نوشته شده است.
- امنیت: public/_headers الگوی هدرهای امنیتی و CSP را دارد؛ پیش از استقرار باید connect-src با مبدأ واقعی API جایگزین شود. npm audit --omit=dev صفر آسیب‌پذیری گزارش کرد و باندل بدون source map ساخته می‌شود.

## صفحات بدون API اختصاصی

| Page | Source | React status | Batch |
| --- | --- | --- | --- |
| Dashboard | مشتق از سفارش‌ها و کاتالوگ | implemented | 8 |
| Reports | مشتق از سفارش‌ها | implemented | 8 |
| Customers | GET `/api/admin/customers` | implemented | 9 |
| Components | بدون API واقعی | unavailable | — |
| جزئیات سفارش | GET `/api/orders/{id}` و timeline | implemented | 10 |
| ویرایش نقش کاربر | بدون endpoint | unavailable | — |
| ساخت/ویرایش کاربر | بدون endpoint | unavailable | — |
| حذف استوری | بدون endpoint | unavailable | — |
