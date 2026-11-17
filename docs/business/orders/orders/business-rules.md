## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-ORD-001 | سفارش | سفارش باید حداقل یک سطر داشته باشد. | `Order.Confirm` | Implemented |
| BR-ORD-002 | سفارش | محصول تکراری در یک سفارش مجاز نیست. | `Order.AddLine` | Implemented |
| BR-ORD-003 | سفارش | DiscountPercent باید ۰-۱۰۰ باشد. | `Order.AddLine` | Implemented |
| BR-ORD-004 | سفارش | Transition وضعیت فقط طبق flow مجاز (Draft→Confirmed→Processing→Shipped→Delivered; Cancelled از Confirmed/Processing). | `Order.ChangeStatus` | Implemented |
| BR-ORD-005 | سفارش | Confirm=true ⇒ PaymentChannelId الزامی است. | `CreateOrderValidator` | Implemented |
