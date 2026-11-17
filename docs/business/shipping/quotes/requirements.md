#### ۴.۴.6 carriesها و إرسال (Shipping)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| ShippingQuote | `.../quote` | POST محاسبه هزینه ارسال (BaseFee یا 0 اگر FreeOverAmount) |

### ۷.۶ حمل‌ونقل (FR-SHP)

**FR-SHP-003 | قیمت‌نامه ارسال (Quote)**
- **بیان**: سیستم باید قیمت ارسال را بر اساس مجموع سبد، روش و منطقه محاسبه کند (FreeOverAmount).
- **وضعیت**: Implemented.
- **منبع**: `QuoteAsync`, `/api/shipping/quote`.
