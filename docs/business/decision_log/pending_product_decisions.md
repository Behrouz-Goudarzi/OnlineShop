---
title: Pending Product Decisions — Cancellation Finance and Adapter Boundaries
id: OS-182
date: 2026-12-09
status: Awaiting product-owner decisions
---

# Pending Product Decisions

This pack turns the five existing cancellation-finance questions and two recorded coverage gaps into explicit decisions for the product owner. It records current evidence and technical consequences without selecting an option or authorizing a financial operation. Where the reviewed sources do not establish alternatives, that limit is stated instead of inventing policy.

**Source reconciliation:** the earlier OS-166 analysis lists handling spent Loyalty points as its own question. The later consolidated decision packet treats that as a dependent detail under the clawback question and includes reporting as its fifth question. This pack follows the consolidated five-question set and keeps spent points as a conditional detail under Loyalty.

## Five financial questions

### 1. Refund initiation after a paid cancellation

**صورت مسئله:** اگر یک سفارش پرداخت‌شده پیش از ارسال لغو شود، آغاز بازپرداخت باید همچنان اقدام جداگانهٔ اپراتور باشد یا خودکار پس از لغو واجد شرایط آغاز شود؟

**گزینه‌های موجود:**

- **A — درخواست جداگانهٔ اپراتور:** جریان ثبت‌شده فعلی یک گام جداگانه برای درخواست بازپرداخت دارد.
- **B — آغاز خودکار:** ثبت درخواست بازپرداخت هم‌زمان با لغو واجد شرایط آغاز شود. مبلغ، مقصد و رفتار تکرار/بازیابی همچنان به تصمیم‌های مستقل نیاز دارند.

**تأثیر فنی:** گزینهٔ A اتصال جدیدی از عملیات لغو به Payments را مطالبه نمی‌کند. گزینهٔ B به اتصال پایدار بین عملیات لغو و درخواست Payments، کلید idempotency و رفتار بازیابی نیاز دارد؛ هیچ‌کدام در این سند انتخاب نمی‌شود.

### 2. پس‌گرفتن امتیاز وفاداری در لغو

**صورت مسئله:** اگر خط یا سفارش پرداخت‌شده لغو و مبلغ آن بازپرداخت شود، آیا امتیاز مربوط به آن ارزش باید پس گرفته شود؟ اگر پاسخ مثبت باشد و بخشی از امتیازها قبلاً خرج شده باشد، چه رفتاری لازم است؟

**گزینه‌های موجود:**

- **A — نگه‌داشتن امتیازهای کسب‌شده:** لغو به‌تنهایی امتیازهای قبلی را تغییر ندهد.
- **B — پس‌گرفتن امتیازهای مربوط به ارزش لغوشده/بازپرداخت‌شده:** مبنای محاسبه، امتیازهای خرج‌شده و رفتار تکرار باید جداگانه تعیین شوند.
- برای امتیازهای قبلاً خرج‌شده، منبع بررسی‌شده سیاست مشخصی برای لغو ثبت نکرده است. قاعدهٔ موجود دربارهٔ Returns جایگزین تصمیم لغو نیست.

**تأثیر فنی:** گزینهٔ A فراخوانی clawback در مسیر لغو نمی‌خواهد. گزینهٔ B به شناسهٔ پایدار عملیات لغو، مبنای مبلغ/امتیاز، رفتار idempotency و قرارداد Loyalty نیاز دارد؛ قرارداد فعلی `ClawbackOnReturnAsync` شناسهٔ `ReturnId` می‌گیرد و هویت مخصوص لغو ندارد.

### 3. مقصد بازپرداخت لغو

**صورت مسئله:** اگر بازپرداخت لغو انجام شود، وجه باید به کیف پول مشتری برگردد یا به درگاه/روش پرداخت اصلی؟

**گزینه‌های موجود:**

- **A — کیف پول:** پیام سناریوی موجود به کیف پول اشاره می‌کند، اما به‌تنهایی اثبات نمی‌کند اعتبار کیف پول انجام شده است.
- **B — درگاه اصلی:** مسیر عمومی Payments مقصد درگاه را می‌پذیرد، اما قاعدهٔ بررسی‌شده‌ای آن را برای لغو انتخاب نکرده است.

**تأثیر فنی:** مقصد انتخابی باید به درخواست Payments، مسیر تکمیل مالی و شواهدی که وضعیت بازپرداخت را تأیید می‌کند منتقل شود. قاعدهٔ مقصد Returnهای بازرسی‌شده به‌تنهایی این انتخاب برای لغو را تعیین نمی‌کند.

### 4. گزارش‌دهی بازپرداخت لغو

**صورت مسئله:** اگر بازپرداخت لغو ثبت یا تکمیل شود، چه وضعیت‌ها و اطلاعاتی باید به مشتری و اپراتور نمایش داده شود؟

**گزینه‌های موجود:**

- در شواهد بررسی‌شده گزینه‌ای برای فیلدها، مخاطبان یا شکل گزارش ثبت نشده است. PO باید مخاطب، اطلاعات لازم و تفاوت وضعیت «درخواست‌شده» با «تأییدشده» را مشخص کند.

**تأثیر فنی:** پس از تعیین مخاطب و فیلدها می‌توان مشخص کرد آیا به projection/API، گزارش BackOffice یا نمایش Storefront نیاز است. تا آن زمان دامنهٔ فنی گزارش‌دهی قابل تعیین نیست.

### 5. متن پیام مشتری و وضعیت بازپرداخت

**صورت مسئله:** اگر لغو ثبت شده ولی مرحلهٔ جداگانهٔ بازپرداخت هنوز انجام نشده است، پیام مشتری باید بگوید اعتبار کیف پول انجام شده یا بگوید بازپرداخت در انتظار پردازش است؟

**گزینه‌های موجود:**

- **A — حفظ عبارتِ تکمیل اعتبار:** با متن فعلی سناریو سازگار است، اما با وضعیت `Partial` و گام جداگانهٔ اپراتور ناسازگاری دارد.
- **B — بیانِ در انتظار پردازش:** گام جداگانهٔ اپراتور را منعکس می‌کند؛ مقصد نهایی بازپرداخت را تعیین نمی‌کند.

**تأثیر فنی:** اگر پیام تکمیل را اعلام کند، باید به شاهد تکمیل مالی متصل باشد. اگر پیام انتظار را اعلام کند، متن و وضعیت پاسخ لغو باید درخواست ثبت‌شده را از اعتبار قطعی جدا کنند.

## Two recorded test-coverage gaps

### Gap 2 — Loyalty clawback behavior and identity

**صورت مسئله:** اگر یک Return با شاهد بازپرداخت موفق نهایی شود، آیا باید در همان مرز نهایی‌سازی، clawback وفاداری بر اساس `ReturnId` اجرا شود؟ اگر درخواست نهایی‌سازی تکرار شود، انتظار می‌رود اثر clawback تکرار نشود؟

**گزینه‌های موجود:**

- **A — اجرای clawback در نهایی‌سازی Return:** با قاعدهٔ D-38 دربارهٔ پس‌گرفتن امتیاز Return هم‌راستا است؛ نتیجه باید به `ReturnId` گره بخورد.
- **B — اجرای clawback در مرز یا گام دیگری:** منبع بررسی‌شده زمان‌بندی جایگزینی برای این اثر تعیین نکرده است؛ PO باید مرز و رفتار retry را مشخص کند.

**تأثیر فنی:** `RefundReturnEndpoint` در کد فعلی شاهد Payments را می‌خواند و Return را نهایی می‌کند، اما در آن مسیر clawback فراخوانی نمی‌کند. گزینهٔ A به اتصال `ILoyaltyService` در مرز مصوب، هویت idempotency بر مبنای `ReturnId` و تست اثر یکتا نیاز دارد. گزینهٔ B به تعریف مرز دیگر و تست همان مرز نیاز دارد. هیچ تغییر محصولی در این مأموریت انجام نمی‌شود.

### Gap 3 — Return-to-Payments adapter mismatches

**صورت مسئله:** اگر `ReturnRequestId` تهی باشد یا سفارش/مشتری/ارز درخواست با اطلاعات پرداخت ناسازگار باشد، آیا درخواست باید پیش از ثبت مالی رد شود؟ جداگانه، اگر `ReturnRequestId` غیرتهی ولی ناموجود/نامرتبط باشد و سایر facts معتبر باشند، آیا اعتماد به شناسهٔ دریافتی از Returns کافی است یا باید وجود و ارتباط آن به‌طور مستقل اعتبارسنجی شود؟

**گزینه‌های موجود:**

- **A — حفظ مرز فعلی:** guardهای موجود mismatchهای سفارش/مشتری/ارز و شناسهٔ تهی را پیش از `RegisterAsync` رد می‌کنند؛ یک `ReturnRequestId` غیرتهی از طرف Returns دریافت می‌شود و adapter آن را به‌طور مستقل در ماژول Returns جست‌وجو نمی‌کند.
- **B — اعتبارسنجی مستقل Return:** پیش از ثبت مالی، وجود و ارتباط `ReturnRequestId` با order/customer از یک قرارداد خواندنی معتبر شود. منبع بررسی‌شده این reader یا گزینه را تعریف نکرده است؛ مرجع و نتیجهٔ دقیق باید تأیید شود.

**تأثیر فنی:** گزینهٔ A با تست‌های منفی برای guardهای موجود و assertion بر عدم ثبت درخواست مالی پوشش داده می‌شود؛ برای Return ID غیرتهیِ نامعتبر باید مرز اعتماد مستند شود. گزینهٔ B به قرارداد خواندن از Returns و تست شکست قبل از ثبت مالی نیاز دارد. تست‌های فعلی linkage معتبر و facts تغییرکرده را دارند، اما این mismatchها را صریحاً پوشش نمی‌دهند.

## Evidence

- `docs/business/orders/orders/decision-packet-cancellation-financials.md` records the five cancellation-finance questions, known options, and the limits of the evidence.
- `docs/business/orders/orders/cancellation-financial-analysis.md` records the five source questions and states that no financial policy is selected.
- `docs/business/orders/orders/cancellation-test-coverage.md` identifies the Loyalty clawback and Return adapter mismatch test gaps.
- `docs/business/orders/orders/cancellation-loyalty-contract.md` records that the existing Loyalty clawback identity is return-specific.
- D-38 in `docs/business/shared/decisions.md` states the existing return clawback rule and non-negative balance guard. The reviewed `RefundReturnEndpoint` has no Loyalty call.
- The adapter evidence is `Services/Payments/Payments/Features/Refunds/ReturnRefundsService.cs`; it checks order/customer/payment/currency facts but does not read the Returns module to verify a non-empty `ReturnRequestId`.

No product answer is selected in this document. Downstream implementation must wait for explicit owner decisions on any behavior that changes customer-visible or financial outcomes.
