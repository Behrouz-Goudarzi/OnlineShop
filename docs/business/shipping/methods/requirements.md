#### ۴.۴.6 carriesها و إرسال (Shipping)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Shipping CRUD | `Services/Shipping/Shipping/Features/{Methods,Zones,DeliverySlots}` |GET/POST/PUT/DELETE روش، منطقه، بازه |
| ShippingQuote | `.../quote` | POST محاسبه هزینه ارسال (BaseFee یا 0 اگر FreeOverAmount) |

**مدل ارسال**: `ShippingMethod` (DeliveryType: Courier/Post/Pickup, BaseFee, FreeOverAmount, EstimatedDays). `ShippingZone` (Province, City). `DeliverySlot` (DayOfWeek, StartTime, EndTime, Capacity).

### ۷.۶ حمل‌ونقل (FR-SHP)

**FR-SHP-001 | تعریف روش ارسال**
- **بیان**: سیستم باید روش‌های ارسال (Courier, Post, Pickup) با هزینه پایه، الحد الأدنى برای ارسال رایگان و روز تخمینی را تعریف کند.
- **وضعیت**: Implemented.
- **منبع**: `ShippingMethod`.

**FR-SHP-004 | مرسوله و رهگیری**
- **بیان**: سیستم باید ایجاد مرسوله و شناسه رهگیری را پشتیبانی کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.
