# REQUIREMENTS-TRACEABILITY-fa-IR.md

> ماتریس ردیابی نیازمندی‌های پروژه OnlineShop  
> وضعیت: Draft — ۱۴۰۵/۰۸/۰۱

## نحوه خواندن
هر سطر یک نیازمندی است. `منبع` نشان می‌دهد نیازمندی از کجا استخراج شده است (`Existing` = از کد/قرارداد استخراج، `Inferred` = استنباط‌شده، `Proposed` = پیشنهادی، `External` = مقررات/خارجی). `وضعیت پوشش` بر اساس طبقه‌بندی فصل ۱۱ سرسندی است. `شواهد` مسیر فایل یا کلاس مربوط است.

---

## ۱۳. نیازمندی‌های غیرعملکردنی (NFR)

| شناسه | منبع |� بیان کوتاه | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|
| NFR-SEC-001 | Existing | JWT احراز هویت | Access Token ≤ ۱۵ دقیقه | Implemented | — | — |
| NFR-SEC-002 | Existing/Partial | JWT Signing Key Production | Secret خارجی، نه hardcoded | Partial (Development hardcoded) | GAP-SEC-KEY | — |
| NFR-SEC-003 | Existing | RBAC endpointهای Admin | [Authorize]("BackOffice") | Implemented | — | — |
| NFR-SEC-004 | Existing | IDOR در سفارشات | مشتری فقط سفارشات خود | Implemented | — | — |
| NFR-SEC-005 | Missing | Callback پرداخت محافظت شده | — | Missing | GAP-001 | — |
| NFR-SEC-006 | Unverified | لاگ بدون PII | Maske PII | Unverified | — | — |
| NFR-SEC-007 | Partial | Rate Limiting OTP | ۵ تلاش | Partial (فقط OTP، نه سطح API) | GAP-010 | — |
| NFR-SEC-008 | Existing | CORS محدود | Policy "WebApp" | Implemented | — | — |
| NFR-SEC-009 | Existing | پیچیدگی رمز عبور | ۸ کاراکتر، عدد، بزرگ، غیرالفانومریکی | Implemented | — | — |
| NFR-SEC-010 | Partial | Audit Trail حساس | جدول AuditLog | Partial (فقط Domain Event برای دو مورد) | GAP-011 | — |
| NFR-PERF-001 | Inferred | پاسخ جستجوی محصول < ۲ ثانیه | DEC-PERF-001 | Unverified | — | — |
| NFR-AVAIL-001 | Missing | SLA د Atéس پذیری | DEC-AVAIL-001 | Missing | — | — |
| NFR-LOC-001 | Existing | fa-IR/en RTL | StorefrontText | Implemented (partial) | — | — |

---

## ۱۴. قواعد کسب‌وکار (BR)

| شناسه | منبع | بیان کوتاه | مسیر فایل | وضعیت |
|---|---|---|---|---|
| BR-CAT-001 | Existing | قیمت Gram = PricePerKilogram / 1000 | `QuantityPricingPolicy.ByWeight` | Implemented |
| BR-CAT-002 | Existing | MinQty و Increment > ۰ | `QuantityPricingPolicy` ctor | Implemented |
| BR-CAT-003 | Existing | درصد تخفیف ۰-۱۰۰ | `QuantityDiscountTier` ctor | Implemented |
| BR-CAT-004 | Existing | Non-stackable override | `Product.CalculatePrice` | Implemented |
| BR-CAT-005 | Existing | Bundle حداقل یک آیتم | `Product.Create` ctor | Implemented |
| BR-CAT-006 | Existing | تگ max ۲۰، طول ۲-۶۴ | `Product.AddTag` | Implemented |
| BR-CAT-007 | Existing | Related max ۲۴، نه self | `Product.AddRelatedProduct` | Implemented |
| BR-CAT-008 | Existing | Archived Edit不可، Publish不可 | `EnsureEditable`, `Publish` | Implemented |
| BR-CRT-001 | Existing | سبد Min/Max/Increment | `CartLine.Set` | Implemented |
| BR-CRT-002 | Existing | Cart.Currency = "USD" | `Cart.Currency` | Implemented (تناقض با بازار ایران) |
| BR-ORD-001 | Existing | سفارش حداقل یک سطر | `Order.Confirm` | Implemented |
| BR-ORD-002 | Existing | محصول تکراری مجاز نیست | `Order.AddLine` | Implemented |
| BR-ORD-003 | Existing | DiscountPercent ۰-۱۰۰ | `Order.AddLine` | Implemented |
| BR-ORD-004 | Existing | Transition وضعیت مجاز | `Order.ChangeStatus` | Implemented |
| BR-ORD-005 | Existing | Confirm ⇒ PaymentChannelId | `CreateOrderValidator` | Implemented |
| BR-INV-001 | Existing | SignedQty ≠ ۰ | `StockLedgerEntry` ctor | Implemented |
| BR-INV-002 | Existing | receipt lines یکسانی Currency | `PurchaseReceipt.AddLine` | Implemented |
| BR-INV-003 | Existing | ReceivedAt ≥ PurchasedAt | `PurchaseReceipt.Receive` | Implemented |
| BR-ACC-001 | Existing | هر سطر Debit یا Credit، نه هر دو | `JournalEntry.AddLine` | Implemented |
| BR-ACC-002 | Existing | Post: Sum Debit == Sum Credit | `JournalEntry.Post` | Implemented |
| BR-ACC-003 | Existing | Post شده قابل تغییر نیست | `JournalEntry.AddLine` | Implemented |
| BR-PAY-001 | Existing | ChannelKind ∈ ۳ نوع | `PaymentChannelKind` | Implemented |
| BR-SHP-001 | Existing | Subtotal ≥ FreeOverAmount ⇒ Fee=۰ | `ShippingMethod.CalculateFee` | Implemented |
| BR-SHP-002 | Existing | Slot end > start | `DeliverySlot.Update` | Implemented |
| BR-IDN-001 | Existing | رمز ۸ کاراکتر+پیچیدگی | `IdentityRegistration` | Implemented |
| BR-IDN-002 | Existing | OTP ۶ رقمی/۵ دقیقه/۵ تلاش | `AuthEndpoints` | Implemented |
| BR-PAY-002 | Proposed | Idempotency Callback | — | Missing | GAP-001 |
| BR-INV-004 | Proposed | جلوگیری از overselling | — | Missing | GAP-002 |
| BR-FIN-001 | Proposed | لینک Order → Invoice → Journal | — | Missing | GAP-003 |
| BR-FIN-002 | Proposed | روش بهای تمام‌شده | — | Missing | DEC-FIN-002 |
| BR-RET-001 | Proposed | سیاست مرجوعی مواد غذایی | — | Missing | DEC-LEGAL-003 |
| BR-CUR-001 | Proposed | واحد پولی رسمی | — | Missing | GAP-006 |

---

## ۱۶. خلاصه Coverage
- **Implemented**: ۶۳ نیازمندی/قاعده
- **Partially Implemented**: ۶ مورد (Cart Quantity int، Cart Currency USD، Accounting no Invoice Link، Inventory Adjustment API، SMS Provider Production, Audit Trail partial)
- **Missing**: ۲۵ مورد (Payment Transaction، Callback، Inventory Reservation، Invoice، POS، Real Weight، Refund، Backup، Rate Limiting API، SKU/Barcode/Expiry، و...)
- **Proposed (تصمیم باز)**: ۱۱ مورد (DEC-*)
- **Unverified**: ۳ مورد (Performance SLA، Logging PII، Production Migrations)

## فصل ۱۸: ماتریس ردیابی (Traceability Matrix)

مشاهده فایل `REQUIREMENTS-TRACEABILITY-fa-IR.md`.

---
