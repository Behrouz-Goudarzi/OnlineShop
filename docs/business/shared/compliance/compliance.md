## فصل ۱۳: امنیت و انطباق (Security & Compliance)

### ۱۳.۱ کنترل‌های امنیتی موجود
1. JWT Authentication با Issuer/Audience validation.
2. Password complexity (ASP.NET Core Identity).
3. Authorization Policyها (BackOffice, AdminOnly, Customer).
4. CORS policy محدود.
5. OTP با محدودیت ۵ تلاش و ۵ دقیقه انقضا.
6. Refresh Token Hash (SHA256) و Revoke در Refresh.
7. ExceptionHandler مركزی (بدون افشای جزئیات داخلی).
8. ValidationEndpointFilter برای تمام Requestها.

### ۱۳.۲ شکاف‌های امنیتی
| شناسه | دارایی | سناریو | ضعف | پیامد | سطح ریسک |
|---|---|---|---|---|---|
| RISK-SEC-001 | JWT Signing Key | افزایشymsal به کلید Development | hardcoded در کد |ñت acceder توکن | High |
| RISK-SEC-002 | Payment Process |utzغياب Transaction پرداخت | پرداخت جعلی/تکراری |}zède کردن وجه | Critical |
| RISK-SEC-003 | OTP |utzذخیره In-memory | Restart باعث از بین رفتن چالش‌ها |uzənمانع赭леخل OTP | Medium |
| RISK-SEC-004 | Logging |utzلاگ حاوی PII | بررسی نشده |uzənافشای اطلاعات | Unverified |
| RISK-SEC-005 | Rate Limiting |utz brute force login/OTP | немає middleware محدودیت |uzənسuciaپاسورد | Medium |

### ۱۳.۳ الزامات امنیتی پیشنهادی
- NFR-SEC-002 را حل کنید (Production Secret).
- Payment Transaction و Idempotency اضافه شود.
- WAF / Rate Limiting middleware اضافه شود.
- Audit Log برای عملیات حساس.
- Penetration Test قبل از Production.

### ۱۳.۴ مقررات و منابع بررسی‌شده (بازار ایران)
| موضوع | دامنه | منبع | نوع الزام | وضعیت پیاده‌سازی |
|---|---|---|---|---|
| واحد پولی (ریال/تومان) | نمایش مبلغ | — | NEEDS LEGAL REVIEW | Missing (USD hardcoded) |
| فاکتور الکترونیکی | فروش | — | NEEDS LEGAL REVIEW | Missing |
| neomacفروش مواد غذایی | برچسب‌گذاری | — | NEEDS LEGAL REVIEW | Missing |
| neomacحماية اطلاعات شخصی | اطلاعات مشتری | — | NEEDS LEGAL REVIEW | Partial (Identity) |
| neomacتجارت الکترونیک | договор فروش | — | NEEDS LEGAL REVIEW | Missing |

**توجه**: تمام موارد حقوقی/مالیاتی در فصل ۱۷ به عنوان `DEC-LEGAL-*` ثبت شده‌اند و نیازمند راستی‌آزمایی Exterior هستند.

---
