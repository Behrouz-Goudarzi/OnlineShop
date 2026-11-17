#### ۴.۴.10 تبلیغات (Advertising)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| Campaign CRUD | `...Features/AdvertisingEndpoints.cs` | کمپین با Placement (Home/Product/ContentPage)، تاریخ شروع/پایان، اولویت، حداکثر نمایش/کلیک |
| Track Impression/Click | `.../impression`, `.../click` | شمارش نمایش و کلیک |
| AdvertisingPolicy | Singleton | Enabled, RequireDisclosure, MaxAdsPerPlacement (۳)، DefaultDurationDays (۳۰)، FrequencyCapHours (۲۴) |

### ۷.۹ تبلیغات (FR-ADV)

**FR-ADV-001 | مدیریت کمپین تبلیغاتی**
- **بیان**: سیستم باید کمپین با placement، تاریخ شروع/پایان، اولویت، حداکثر نمایش/کلیک را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `Campaign`.

**FR-ADV-002 | نمایش بنر در placement**
- **بیان**: سیستم باید بنرهای فعال و منقضی‌نشده را در placement (Home/Product/ContentPage) نمایش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetPlacementAsync`.
