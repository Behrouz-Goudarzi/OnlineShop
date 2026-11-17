#### ۴.۴.3 سفارش (Orders)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateOrder | `...Features/Orders/Commands/CreateOrder/CreateOrderEndpoint.cs` | POST `/api/orders`، سطر سفارش از `CatalogProductSnapshot` (price snapshot)، Confirm اختیاری |
| ChangeOrderStatus | `...Commands/ChangeOrderStatus/...` | تغییر وضعیت (Draft→Confirmed→Processing→Shipped→Delivered/Cancelled) |
| GetOrders | `...Queries/GetOrders/...` | لیست سفارش‌ها |

**مدل سفارش**: `Order` با `OrderStatus {Draft, Confirmed, Processing, Shipped, Delivered, Cancelled}`. `OrderLine` (ProductId, ProductName, UnitPrice, Quantity, DiscountPercent). `Total = Sum(Lines.Total) + ShippingFee`. `OrderLine.Total = UnitPrice * Quantity * (1 - DiscountPercent/100)`.

**نکات مهم**:
- **بدون بررسی موجودی** در زمان CreateOrder.
- **بدون تراکنش پرداخت** در زمان CreateOrder (PaymentChannelId اختیاری، بدون Validate پرداخت).
- Quantity در OrderLine از نوع `decimal` است.
- Transition وضعیت 강制ی شده در Domain (InvalidOperationException در Transition نامعتبر).
- CustomerIdnullable (سفارش میهمان یا کاربر ثبت‌شده).
- Shipping Fee ذخیره می‌شود اما متد Prosedure محاسبه Shipping در Orders نیست ( Shipping Service جداگانه).

### ۷.۳ سفارش (FR-ORD)

**FR-ORD-001 | ثبت سفارش آنلاین**
- **بیان**: سیستم باید ثبت سفارش از سبد خرید با قیمت لحظه‌ای (snapshot)، مشتری (ثبت‌شده یا مهمان)، روش پرداخت و ارسال را支持 کند.
- **وضعیت**: Implemented (بدون بررسی موجودی وwithout Trांanza پرداخت).
- **منبع**: `CreateOrderHandler`, `CreateOrderEndpoint`.
- **قواعد**: سفارش باید حداقل یک سطر داشته باشد؛ محصول تکراری در سفارش مجاز نیست؛ DiscountPercent ۰-۱۰۰.
- **نکته**: `Confirm=true` ⇒ PaymentChannelId الزامی است.
- **اولویت**: Must Have.

**FR-ORD-002 | تغییر وضعیت سفارش**
- **بیان**: سیستم باید transitionهای مجاز وضعیت سفارش را اعمال کند: Draft→Confirmed→Processing→Shipped→Delivered; Cancelled از Confirmed/Processing.
- **وضعیت**: Implemented.
- **منبع**: `Order.ChangeStatus`, `ChangeOrderStatusHandler`.
- **اولویت**: Must Have.

**FR-ORD-003 | خواندن سفارش‌ها**
- **بیان**: سیستم باید لیست سفارش‌ها را با فیلتر/status برگرداند.
- **وضعیت**: Implemented.
- **منبع**: `GetOrdersEndpoint`, `GetOrdersHandler`.

**FR-ORD-004 | محاسبه جمع سفارش**
- **بیان**:系統 باید Total = Sum(OrderLine.Total) + ShippingFee را محاسبه کند.
- **وضعیت**: Implemented.
- **منبع**: `Order.Total`, `OrderLine.Total`.

**DEC-ORD-001 (تصمیم باز)**: آیا بررسی موجودی قبل از Confirm سفارش الزامی باشد؟ (فعلاً غایب است)
**DEC-ORD-002 (تصمیم باز)**: آیا تایید پرداخت باید قبل از Confirm سفارش باشد؟ (فعلاً غایب است)
