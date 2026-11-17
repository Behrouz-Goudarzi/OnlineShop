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
