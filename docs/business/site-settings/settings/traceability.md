## ۱۰. تنظیمات سایت (FR-SIT)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-SIT-001 | Existing | تنظیمات عمومی سایت | `SiteSetting`, `SiteSettingsEndpoints` | نام، لوگو، متا، شبکه‌های اجتماعی، نگهداری | Implemented | — | — |
| FR-SIT-002 | New | متن و تصویر هیروی فروشگاه و نشان اعتماد | `SiteSetting`, `UpdateSiteSettings`, `PublicSiteSettingsResponse`, `TrustBadgeSlot` | فیلدهای هیرو عمومی و جایگاه نشان اعتماد فقط برای HTTPS و میزبان CSP مجاز | Implemented (migration pending deployment) | میزبان فروشندهٔ نشان باید با مبدأ CSP هم‌خوان شود | تنظیم سایت + CSP وب‌سرور |

---
