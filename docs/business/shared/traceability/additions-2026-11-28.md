# افزوده‌های ماتریس ردیابی — ۱۴۰۵/۰۹/۰۷

این فایل ردیف‌های جدید ماتریس ردیابی را برای نیازمندی‌هایی ثبت می‌کند که پیش از این
در `docs/business` مستند نشده بودند. جدول اصلی در `docs/business/shared/traceability/traceability.md` است.

## قیمت‌گذاری و ترویج

| شناسه | بیان کوتاه | سند | وضعیت | شاهد در کد | آزمون |
| --- | --- | --- | --- | --- | --- |
| FR-PRM-001 | تخفیف درصدی و مبلغی محصول | `pricing/promotions/requirements.md` | Implemented | `Product.AddDiscountPolicy` | ندارد |
| FR-PRM-002 | تخفیف پله‌ای | `pricing/promotions/requirements.md` | Implemented | `ChangeDiscountTiersHandler` | ندارد |
| FR-PRM-003 | تخفیف زمان‌دار | `pricing/promotions/requirements.md` | Missing | — | — |
| FR-PRM-004 | کوپن | `pricing/promotions/requirements.md` | Missing | — | — |
| FR-PRM-005 | باشگاه مشتریان و امتیاز | `pricing/promotions/requirements.md` | Missing | — | — |
| FR-PRM-006 | معرفی دوستان | `pricing/promotions/requirements.md` | Missing | — | — |
| FR-PRM-007 | کارت هدیه | `pricing/promotions/requirements.md` | Missing | — | — |

## مشتریان و CRM

| شناسه | بیان کوتاه | سند | وضعیت | شاهد در کد | آزمون |
| --- | --- | --- | --- | --- | --- |
| FR-CRM-001 | پروفایل یکتا | `customers/crm/requirements.md` | Partial | `GET/PUT /api/auth/me` | ندارد |
| FR-CRM-002 | دفترچهٔ آدرس | `customers/crm/requirements.md` | Missing | — | — |
| FR-CRM-003 | بخش‌بندی و RFM | `customers/crm/requirements.md` | Missing | — | — |
| FR-CRM-004 | یادداشت مشتری | `customers/crm/requirements.md` | Missing | — | — |
| FR-CRM-005 | اعلان بازگشت به موجودی | `customers/crm/requirements.md` | Missing | — | — |
| FR-CRM-006 | تیکت پشتیبانی | `customers/crm/requirements.md` | Missing | — | — |
| FR-CRM-007 | سبد رهاشده | `customers/crm/requirements.md` | Missing | — | — |

## گزارش‌ها

| شناسه | بیان کوتاه | سند | وضعیت | شاهد در کد | آزمون |
| --- | --- | --- | --- | --- | --- |
| FR-RPT-001 | شاخص‌های بازهٔ تاریخ | `reports/dashboard/requirements.md` | Partial (کلاینت) | `ReportsPage.tsx` | ندارد |
| FR-RPT-002 | روند فروش | `reports/dashboard/requirements.md` | Missing | — | — |
| FR-RPT-003 | پرفروش و کم‌موجود | `reports/dashboard/requirements.md` | Missing | — | — |
| FR-RPT-004 | زیان ناموجودی | `reports/dashboard/requirements.md` | Missing | — | — |
| FR-RPT-005 | کوهورت | `reports/dashboard/requirements.md` | Missing | — | — |
| FR-RPT-006 | عملکرد کوپن | `reports/dashboard/requirements.md` | Missing | — | — |
| FR-RPT-007 | خروجی CSV | `reports/dashboard/requirements.md` | Missing | — | — |

## دسترسی و حسابرسی

| شناسه | بیان کوتاه | سند | وضعیت | شاهد در کد | آزمون |
| --- | --- | --- | --- | --- | --- |
| RBAC-MATRIX | ماتریس نقش‌ها | `shared/rbac/permissions-matrix.md` | Implemented | `IdentityRegistration.cs`, `permissions.ts` | ندارد |
| FR-AUD-001 | ثبت خودکار عملیات حساس | `shared/rbac/README.md` | Partial (access trail) | `Services/Audit/Audit`, `AuditTrailMiddleware` | `AuditEntryTests` |
| FR-AUD-002 | مشاهدهٔ ردپای حسابرسی | `shared/rbac/README.md` | Partial | `GET /api/admin/audit`, `AuditPage.tsx` | — |

## شکاف‌های بسته‌شده نسبت به سند قبلی

| شناسه قبلی | وضعیت جدید | شاهد |
| --- | --- | --- |
| GAP-001 (تراکنش پرداخت) | بسته شد | `Services/Payments/Payments/Domain/PaymentTransaction.cs` |
| GAP-002 (رزرو موجودی) | بسته شد | `Services/Inventory/Inventory/Domain/Stock/StockReservation.cs`, `InventoryReservationService` |
| GAP-010 (Rate Limiting) | بسته شد | `Presentations/Api/Infrastructure/Security/RateLimiting.cs` |
| GAP-006 (واحد پول) | بسته شد | `Shared.Seedwork.CurrencyOptions` |
