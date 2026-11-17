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
