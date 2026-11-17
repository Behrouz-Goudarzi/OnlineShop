## ۶. حمل‌ونقل (FR-SHP)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-SHP-001 | Existing | تعریف روش ارسال | `ShippingMethod`, `Features/Methods` | Courier/Post/Pickup، BaseFee، FreeOverAmount | Implemented | — | — |
| FR-SHP-002 | Existing | منطقه و بازه تحویل | `ShippingZone`, `DeliverySlot` | استان/شهر، روز، ساعت، ظرفیت | Implemented | — | — |
| FR-SHP-003 | Existing | قیمت‌نامه ارسال | `Features/Quotes/Queries/GetShippingQuote`, `/api/shipping/quote` | FreeOverAmount ⇒ ۰،infty BaseFee | Implemented | — | — |
| FR-SHP-004 | Missing | مرسوله و رهگیری | — | Shipment Entity با TrackId | Missing | GAP-SHIPMENT | Carrier خارجی |

---
