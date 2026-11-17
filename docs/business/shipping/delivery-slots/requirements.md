#### ۴.۴.6 carriesها و إرسال (Shipping)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Shipping CRUD | `Services/Shipping/Shipping/Features/{Methods,Zones,DeliverySlots}` |GET/POST/PUT/DELETE روش، منطقه، بازه |

**FR-SHP-002 | منطقه و بازه تحویل**
- **بیان**: سیستم باید منطقه (استان/شهر) و بازه زمانی تحویل (روز، ساعت شروع/پایان، ظرفیت) را تعریف کند.
- **وضعیت**: Implemented.
- **منبع**: `ShippingZone`, `DeliverySlot`.
