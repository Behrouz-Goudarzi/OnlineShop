## فصل ۱۷: اولویت‌بندی و نقشه راه پیشنهاchny

### ۱۷.1 روش MoSCoW

**Must Have**:
- FR-CAT-001 تا FR-CAT-013 (کاتالوگ)
- FR-CRT-001 تا FR-CRT-005 (سبد)
- FR-ORD-001 تا FR-ORD-004 (سفارش)
- FR-PAY-001 (تعریف کانال)
- FR-INV-001 تا FR-INV-005 (انبار پایه)
- FR-SHP-001 تا FR-SHP-003 (ارسال پایه)
- FR-FIN-001 تا FR-FIN-003 (حسابداری پایه)
- FR-IDN-001 تا FR-IDN-004 (هویت)
- FR-CMS-001 تا FR-CMS-003 (CMS)
- FR-ADV-001, FR-ADV-002 (تبلیغات)
- FR-SIT-001 (تنظیمات)
- FR-ENG-001, FR-ENG-002 (تعامل)
- GAP-001 (پرداخت Transaction)، GAP-002 (رزرو موجودی)، GAP-003 (فاکتور)

**Should Have**:
- FR-PAY-002, FR-PAY-003, FR-PAY-004 (پردازش پرداخت، Callback، استرداد)
- FR-INV-006, FR-INV-007 (بررسی و رزرو موجودی)
- FR-FIN-004, FR-FIN-005 (فاکتور، COGS)
- FR-SHP-004 (مرسوله)
- GAP-005 (وزن واقعی)، GAP-006 (واحد پولی)، GAP-008 (مرجوعی)

**Could Have**:
- FR-OPS-001 تا FR-OPS-003 (بک‌آپ، مانیتورینگ، Rate Limiting)
- DEC-CMS-001 (Renderer محتوا)

**Won't Have in Current Scope**:
- فروش حضوری کامل (POS) — برای نسخه ۲
- App Storeهای Native — فقط PWA

### ۱۷.2 نقشه راه (تحزئیاتی، نه قطعی)
1. نسخه α: fixing Currency (تومان/ریال) + Payment Transaction skeleton.
2. نسخه β: Inventory Reservation + Order→Invoice link.
3. نسخه γ: POS + Weight real + Refund.
4. نسخه δ: Backup/DR + Rate Limiting + Audit Trail.

> **توجه**: این نقشه راه پیشنهادی است و نیاز به تأیید صاحب کسب‌وکار دارد.

---
