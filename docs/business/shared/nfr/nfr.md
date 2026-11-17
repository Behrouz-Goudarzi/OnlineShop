### ۶.۲۱ قطعی سرویس خارجی (پیامک / درگاه / حمل)
- **وضعیت فعلی**: هیچ Retry / Circuit Breaker / Fallback تعریف نشده است.

### ۶.۲۲ بازیابی اطلاعات پس از خطای سیستمی
- **وضعیت فعلی**: استراتژی بک‌آپ و بازیابی تعریف نشده است.

---

### ۷.۱۳ بازیابی و اپراتوری (Operations) — غایب
- **FR-OPS-001 | بک‌آپ و بازیابی**: Missing.
- **FR-OPS-002 | مانیتورینگ و لاگ**: Partial (Serilog Console در API).
- **FR-OPS-003 | Rate Limiting**: Missing (bulk در API تعریف نشده است).

---

## فصل ۱۲: نیازمندی‌های غیرعملکردنی (NFR)

هر NFR قابل سنجش است. پارامترهای نامشخص با DEC-… مشخص شده‌اند.

### ۱۲.۱ امنیت (NFR-SEC)

| شناسه | بیان | معیار پذیرش | وضعیت |
|---|---|---|---|
| NFR-SEC-001 | احراز هویت باید JWT باشد با Access Token کوتاه‌مدت. | Access Token ≤ ۱۵ دقیقه؛ Refresh Token hashed در DB. | Implemented |
| NFR-SEC-002 | کلید امضای JWT در Production نمی‌تواند hardcoded باشد. | در Production از Secret Store/Env؛ Development key رد شود. | Partial (Development hardcoded) |
| NFR-SEC-003 | کنترل دسترسی بر اساس نقش (RBAC) برای endpointهای Admin. | [Authorize]("BackOffice") / "AdminOnly" روی تمام commandهای Admin. | Implemented |
| NFR-SEC-004 | جلوگیری از دسترسی سطح شیء (IDOR/BOLA) در سفارشات. | مشتری فقط سفارشات خود را می‌بیند (CustomerId filter). | Implemented |
| NFR-SEC-005 | محافظت از Callback پرداخت (به ویژگی غایب اشاره می‌شود). | — | Missing (Transaction غایب) |
| NFR-SEC-006 | لاگ نباید حاوی اطلاعات حساس (کارت، رمز) باشد. | Serilog Console بدون Mask کردن صریح برای حروف حساس — Needs review. | Unverified |
| NFR-SEC-007 | Rate Limiting برای احراز هویت و OTP. | محدودیت دفعات OTP ۵ تلاش وجود دارد؛ Rate Limiting سطح API غایب است. | Partial |
| NFR-SEC-008 | CORS فقط برای Origins معتبر. | Policy "WebApp" با WithOrigins محدود. | Implemented |
| NFR-SEC-009 | رمز عبور باید پیچیدگی داشته باشد. | ۸ کاراکتر، عدد، بزرگ، غیرالفانومریکی. | Implemented |
| NFR-SEC-010 | Audit Trail برای تغییرات حساس (قیمت، موجودی، وضعیت سفارش). | Domain Event برای CreateProduct/PurchaseReceiptReceived وجود دارد؛ Audit Trail عمومی غایب است. | Partial |

### ۱۲.۲ کارایی (NFR-PERF)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-PERF-001 | پاسخ API جستجوی محصولات. | < ۲ ثانیه برای ۱۰۰۰ محصول (DEC-PERF-001) | Unverified |
| NFR-PERF-002 | بارگذاری سبد خرید. | < ۱ ثانیه | Unverified |
| NFR-PERF-003 | صفحه‌بندی查�هها. | PageSize ≤ ۱۰۰ | Implemented (GetProductsValidator) |

### ۱۲.۳ دسترس‌پذیری (NFR-AVAIL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-AVAIL-001 | دسترس‌پذیری API. | SLA تعریف نشده (DEC-AVAIL-001) | Missing |
| NFR-AVAIL-002 | PWA fallback آفلاین. | Shell cached، responseهای API cache نمی‌شوند. | Implemented (partial) |

### ۱۲.۴ قابلیت اطمینان (NFR-REL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-REL-001 | inconsistency دیتابیس Cross-service. | هر سرویس DB جداگانه؛ بدون Transaction trسوز. | Implemented (معماری) |
| NFR-REL-002 | ذخیره پرداخت ناموفق. | — | Missing |

### ۱۲.۵ مقیاس‌پذیری (NFR-SCAL)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-SCAL-001 | تعداد کاربران همزمان. | تعریف نشده (DEC-SCAL-001) | Missing |

### ۱۲.۶ حریم خصوصی (NFR-PRIV)
| شناسه | بیان | معیار | وضعیت |
|---|---|---|---|
| NFR-PRIV-001 | حذف اطلاعات کاربر (Right to be Forgotten). | — | Missing |
| NFR-PRIV-002 | لاگ بدون PII. | — | Unverified |

### ۱۲.۷ سایر NFRها (Maintainability, Observability, Backup, Deployment, Compatibility, Localization, Data Retention, Disaster Recovery)
تمامی موارد بالا در نسخه فعلی تعریف نشده یا جزئی است:
- **Observability**: Serilog Console فقط در API (NFR-OBS-001: Partial).
- **Backup/Recovery**: تعریف نشده (NFR-BAK-001: Missing).
- **Localization**: fa-IR/en در StorefrontText وجود دارد (NFR-LOC-001: Implemented partial).
- **Accessibility UI**: فوکوس کیبورد حفظ شده، reduced-motion (NFR-ACC-001: Partial).
- **Maintainability**: Vertical Slice و Modular Monolith (NFR-MNT-001: Implemented).

---
