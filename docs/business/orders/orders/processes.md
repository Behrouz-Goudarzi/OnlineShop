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
