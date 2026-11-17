## فصل ۱۵: شکاف‌ها و نقایص (GAP Analysis)

مشابهه فایل `GAP-ANALYSIS-fa-IR.md`. خلاصه مهم‌ترین شکاف‌ها:

| شناسه شکاف | حوزه | شرح |
|---|---|---|
| GAP-001 | پرداخت | Transaction پرداخت، Callback، Idempotency غایب است. |
| GAP-002 | انبار | رزرو و آزادسازی موجودی، جلوگیری از فروش بیش از موجودی غایب است. |
| GAP-003 | حسابداری | فاکتور فروش، لینک سفارش→فاکتور، بهای تمام‌شده غایب است. |
| GAP-004 | فروش حضوری | POS/workflow فروش حضوری غایب است (فقط StockMovementKind.RetailSale تعریف شده). |
| GAP-005 | وزن واقعی | 워크فلوCompare وزن درخواستی vs واقعی و بازپرداخت اختلاف غایب است. |
| GAP-006 | واحد پولی | Cart.Currency و پاسخ‌ها "USD" در حالی که بازار ایران تومان/ریال است. |
| GAP-007 | پیامک | Provider SMS برای OTP و اعلان غایب است. |
| GAP-008 | مرجوعی | Return/Refund Entity و workflow غایب است. |
| GAP-009 | بک‌آپ/بازیابی | استراتژی بک‌آپ و DRP تعریف نشده است. |
| GAP-010 | Rate Limiting | محدودیت سطح API غایب است. |
| GAP-011 | Audit Trail | لاگ عملیات حساس (قیمت، موجودی، وضعیت) غایب است. |
| GAP-012 |货架ماث | SKU، بارکد، سری/باتچ، تاریخ انقضا غایب است. |

---

# GAP-ANALYSIS-fa-IR.md

> فهرست تفصیلی شکاف‌های محصول OnlineShop (فروشگاه اینترنتی مواد غذایی)  
> وضعیت: Draft — ۱۴۰۵/۰۸/۰۱

## روش ثبت
هر شکاف با شناسه یکتا، حوزه، شرح وضعیت موجود، نیازمندی مرتبط، مدرک، اثر کسب‌وکار، ریسک، شدت، اولویت، راه‌حل پیشنهادی و تصمیم‌های مورد نیاز ثبت شده است. Schmidt‌بندی شدت بر اساس تأثیر즈й西risک و احتمال وقوع است.

---

## لیست شکاف‌ها

### GAP-001 — تراکنش پرداخت (Payment Transaction)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-001 |
| **حوزه** | پرداخت (Payments) |
| **وضعیت موجود** | تنها `PaymentChannel` (OnlineGateway, PosCash, PosWelfare) تعریف شده است. هیچ Entity `PaymentTransaction` وجود ندارد؛ هیچ Process دهنده، Callback، وضعیت تراکنش (موفق/نام fracaso/معلق) و Idempotency وجود ندارد. سفارش فقط `PaymentChannelId` را نگه می‌دارد. |
| **نیازمندی مرتبط** | FR-PAY-002، FR-PAY-003، FR-PAY-004 |
| **مدرک** | `Services/Payments/Payments/Domain/Channels/PaymentChannel.cs`؛ `Registration.cs` فقط MapCreatePaymentChannel و MapGetPaymentChannels |
| **اثر کسب‌وکار** | امکان پرداخت واقعی آنلاین وجود نمی‌کند؛ سفارش نمی‌تواند Confirm شود با اطمینان دریافت وجه. |
| **ریسک** | پرداخت تکراری، Verlust وجه، عدم تطبیق سفارش و پرداخت، عدمpercibo득د مشتری. |
| **شدت** | Critical |
| **اولویت** | Must Have |
| **راه‌حل پیشنهادی** | اضافه کردن Aggregate `PaymentTransaction` با وضعیت‌ها (Initiated, Success, Failed, Pending, Unknown)، Endpoint Callback درگاه، کلید Idempotency، وvalidate سمت سرور مبلغ و سفارش. |
| **تصمیم‌های مورد نیاز** | DEC-PAY-001 (انتخاب درگاه)، DEC-PAY-002 (رابط Callback)، DEC-PAY-003 (سياست استرداد) |

---

### GAP-002 — رزرو و آزادسازی موجودی (Inventory Reservation)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-002 |
| **حوزه** | انبار (Inventory) + سفارش (Orders) |
| **وضعیت موجود** | `StockLedgerEntry` و `StockMovementKind` (PurchaseReceipt, RetailSale, TransferOut, TransferIn, Adjustment) وجود دارد. اما هیچ مکانیزم رزرو موجودی در زمان Създаване سفارش و آزادسازی در زمان لغو وجود ندارد. در `CreateOrderHandler` هیچ بررسی موجودی انجام نمی‌شود. |
| **نیازمندی مرتبط** | FR-INV-006، FR-INV-007 |
| **مدرک** | `Services/Orders/Orders/Features/Orders/Commands/CreateOrder/CreateOrderHandler.cs` (بدون تماس با Inventory)؛ `Services/Inventory/Inventory/Domain/Stock/StockMovementKind.cs` |
| **اثر کسب‌وکار** | فروش بیش از موجودی (overselling) امکان‌پذیر است؛ سفارش‌هایی که قابل تحویل نیستند ثبت می‌شوند. |
| **ریسک** | نارضایتی مشتری، لغو سفارش‌های多数،insert过多) pérdida reputación. |
| **شدت** | Critical |
| **اولویت** | Must Have |
| **راه‌حل پیشنهادی** | افزودن Entity `InventoryReservation` با وضعیت (Reserved, Released, Consumed) و 트انزакция Cross-service (یا Saga) بین Orders و Inventory؛ StockMovementKind.SaleReservation و SaleConsumption. |
| **تصمیم‌های مورد نیاز** | DEC-INV-001 (سياست رزرو سخت یا نرم)، DEC-ORD-001 (بررسی موجودی قبل از Confirm) |

---

### GAP-003 — فاکتور فروش و لینک حسابداری (Sales Invoice & Accounting Link)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-003 |
| **حوزه** | حسابداری (Accounting) + سفارش (Orders) |
| **وضعیت موجود** | حسابداری doublet-entry وجود دارد (`Account`, `JournalEntry`, `JournalLine` با Validate تساوی Debit/Credit). اما هیچ `Invoice` (فاکتور فروش) وجود ندارد و هیچ لینکی بین `Order` و `JournalEntry` ایجاد نمی‌شود. آثار مالی فروش به صورت خودکار در دفتر generality ثبت نمی‌شود. |
| **نیازمندی مرتبط** | FR-FIN-004، FR-FIN-005 |
| **مدرک** | `Services/Accounting/Accounting/Domain/Journals/JournalEntry.cs`؛ `Services/Orders/Orders/Domain/Orders/Order.cs` (بدون InvoiceId یا JournalEntryId) |
| **اثر کسب‌وکار** | عدم امکان تولید صورتحساب و فاکتور الکترونیکی؛ عدم تطبیق فروش و حسابداری؛ مشکل در بررسی مالیاتی. |
| **ریسک** | عدم conformی با مقررات مالیاتی؛ خطای báo cáo مالی؛)*

| **شدت** | Critical |
| **اولویت** | Must Have |
| **راه‌حل پیشنهادی** | افزودن Entity `SalesInvoice` با شماره فاکتور، تاریخ، مبلغ، مالیات، لینک به Order، و ایجاد خودکار `JournalEntry` در زمان تایید فروش (Debit AccountsReceivable / Credit Sales Revenue). |
| **تصمیم‌های مورد نیاز** | DEC-FIN-001 (سطح حسابداری)، DEC-FIN-002 (روش بهای تمام‌شده)، DEC-LEGAL-002 (فاکتور الکترونیکی ایران) |

---

### GAP-004 — فروش حضوری (POS / Retail Sale)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-004 |
| **حوزه** | فروش حضوری / انبار |
| **وضعیت موجود** | `StockMovementKind.RetailSale` تعریف شده است (amount=2). اما هیچ UI/Workflow فروش حضوری، صفحه POS، ثبت فروش توسط فروشنده، چاپ رسید، مدیریت 쉬فت صندوق و مغایرت صندوق وجود ندارد. |
| **نیازمندی مرتبط** | (فصل ۶.۶ از SRS) |
| **مدرک** | `Services/Inventory/Inventory/Domain/Stock/Enumerations/StockMovementKind.cs` |
| **اثر کسب‌وکار** | فروشگاه نمی‌تواند در حالت حضوری فروش انجام دهد؛ موجودی آنلاین و حضوری همگام نیست. |
| **ریسک** | تفکیک گزارش فروش، مغایرت صندوق، فروش بدون ثبت موجودی. |
| **شدت** | High |
| **اولویت** | Could Have (نسخه ۲) |
| **راه‌حل پیشنهادی** | ماژول POS در BackOffice یا سیستم خارجی؛ StockMovementKind.RetailSale را در زمان فروش فعال‌ساز و ledger ثبت کند؛ transición بین کانال‌ها. |
| **تصمیم‌های مورد نیاز** | DEC-POS-001 (دامنه فروش حضوری)، DEC-INV-002 (همگام‌سازی موجودی onion/offline) |

---

### GAP-005 — وزن واقعی و تفاوت وزن (Real Weight vs Ordered Weight)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-005 |
| **حوزه** | بسته‌بندی و ارسال (Pick & Pack) |
| **وضعیت موجود** | `WeightQuantity` (گرم) در Catalog وجود دارد؛ `CartLine.Quantity` از نوع `int` است. هیچ 워크فلو وزن‌کشی واقعی، ثبت اختلاف وزن، بازپرداخت مابه‌تفاوت یا محدودیت تحمل Weight وجود ندارد. |
| **نیازمندی مرتبط** | (فصل ۶.۷ از SRS) |
| **مدرک** | `Services/Catalog/Catalog/Domain/Products/ValueObjects/WeightQuantity.cs`؛ `Services/Cart/Cart/Domain/Carts/Entities/CartLine.cs` (Quantity:int) |
| **اثر کسب‌okes** | برای مواد غذایی فله‌ای، تفاوت وزن تخمینی و واقعی می‌تواند باعث اختلاف مبلغ و نارضایتی مشتری شود. |
| **ریسک** | اختلاف مبلغ فاکتور و پرداخت، Verlust未收، 불만 مشتری. |
| **شدت** | High |
| **اولویت** | Should Have |
| **راه‌حل پیشنهادی** | افزودن `ActualWeight` به OrderLine/Shipment؛ 워크فلو compare و بازپرداخت/در Collect difference؛ ترازو integrasy. |
| **تصمیم‌های مورد نیاز** | DEC-WEIGHT-001 (حد تحمل اختلاف وزن)، DEC-WEIGHT-002 (روند تایید مشتری برای اختلاف زیاد) |

---

### GAP-006 — واحد پولی (Currency Consistency)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-006 |
| **حوزه** | همه (Global) |
| **وضعیت موجود** | `Cart.Currency` hardcoded `"USD"`؛ پاسخ عمومی Catalog `"تومان"`؛ پاسخ ادمین Catalog `"USD"`؛ `OrderReceipt.Currency` پیش‌فرض `"USD"`. بازار ایران از ریال/تومان استفاده می‌کند. |
| **نیازمندی مرتبط** | DEC-CUR-001 |
| **مدرک** | `Services/Cart/Cart/Domain/Carts/Cart.cs` (Currency="USD")؛ `GetProductsHandler.cs` (خط 47 "تومان" و خط 112 "USD") |
| **اثر کسب‌وکار** | 고객 در گonaward با ارز نامشخص روبه‌رو می‌شود؛ گزارش‌های مالی با ارز مخلوط. |
| **ریسک** | خطای محاسبية، نارضایتی مشتری، عدم conform با بازار هدف. |
| **شدت** | Critical |
| **اولویت** | Must Have |
| **راه‌حل پیشنهادی** | تعیین واحد پولی رسمی (تومان یا ریال)، حذف hardcoded "USD"، اضافه کردن فیلد Currency به Cart و Order، نرخ تبدیل اگر لازم است. |
| **تصمیم‌های مورد نیاز** | DEC-CUR-001 (واحد پولی) |

---

### GAP-007 — پیامک (SMS Provider)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-007 |
| **حوزه** | هویت / اعلان |
| **وضعیت موجود** | OTP در `AuthEndpoints` در حافظه (`ConcurrentDictionary`) ثبت و در Development کد نمایش داده می‌شود. هیچ Provider SMS واقعی،杉 Template و propagate∫ اعلان وضعیت سفارش وجود ندارد. |
| **نیازمندی مرتبط** | (فصل ۶.۱۱ / ۶.۱۳ از SRS) |
| **مدرک** | `Services/Identity/Identity/Features/Auth/AuthEndpoints.cs` (RequestOtpAsync) |
| **اثر کسب‌وکار** | در Production OTP نمی‌تواند ارسال شود؛ مشتری وضعیت سفارش را از طریق پیامک نمی‌دریابد. |
| **ریسک** | عدمpercibo득د OTP، عدمpercibo득د اعلان، عدم経営러기. |
| **شدت** | Medium |
| **اولویت** | Should Have |
| **راه‌حل پیشنهادی** | انتزاع `ISmsProvider` با Implementasyon برای پیامک ایران؛ اعلان وضعیت سفارش (Confirmed, Shipped, Delivered). |
| **تصمیم‌های مورد نیاز** | DEC-SMS-001 (arsanh SMS)، DEC-SMS-002 (템پلیت) |

---

### GAP-008 — مرجوعی و استرداد وجه (Return & Refund)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-008 |
| **حوزه** | سفارش، پرداخت، انبار |
| **وضعیت موجود** | هیچ Entity `Return`, `Refund`, `CreditMemo` وجود ندارد. OrderStatus فقط تا `Cancelled` می‌رسد و هیچ workflow مرجوعی کالا و استرداد وجه وجود ندارد. |
| **نیازمندی مرتبط** | FR-PAY-004 (partial) |
| **مدرک** | `Services/Orders/Orders/Domain/Orders/Enumerations/OrderStatus.cs` (بدون Returned/Refunded) |
| **اثر کسب‌وکار** | عدم امکان مرجوعی مواد غذایی (مهم برای سلامت و مشتری)، عدم انطباق با политика مرجوعی. |
| **ریسک** | نارضایتی مشتری، نقض حقوق مصرف‌کننده،困难 در تسویه مالی. |
| **شدت** | High |
| **اولویت** | Should Have |
| **راه‌حل پیشنهادی** | افزودن `ReturnRequest` با وضعیت، نوع (کامل/جزئي)، دلیل، لینک به Order، و `RefundTransaction` لینک به PaymentTransaction. |
| **تصمیم‌های مورد نیاز** | DEC-RET-001 (سیاسة مرجوعی مواد غذایی)، DEC-RET-002 (هزیمت برنده مرجوعی)، DEC-LEGAL-003 |

---

### GAP-009 — بک‌آپ و بازیابی災'opération (Backup & Disaster Recovery)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-009 |
| **حوزه** | زیرسخت / عملیات |
| **وضعیت موجود** | هیچ استراتژی بک‌آپ، RPO/RTO، بازیابی disaster، یا استراتژی Rolling Update تعریف نشده است. |
| **نیازمندی مرتبط** | FR-OPS-001 |
| **مدرک** | غایب (هیچ کد یا پیکربندی برای بک‌آپ) |
| **اثر کسب‌okes** | در صورت خرابی دیتابیس، داده‌های سفارش، موجودی و حسابداریдаst يمكن استعادة نشود. |
| **ریسک** | از دست رفتن داده، downtim طولانی،づ월ت فقدان اطلاعات پولی. |
| **شدت** | High |
| **اولویت** | Could Have |
| **راه‌حل پیشنهادی** | بک‌آپ روزانه SQL Server، استراتژی Point-in-Time Recovery،�ر runbook بازیابی. |
| **تصمیم‌های مورد نیاز** | DEC-OPS-001 (RPO/RTO)، DEC-OPS-002 (فرิکانس بک‌آپ) |

---

### GAP-010 — Rate Limiting و Brute Force (سطح API)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-010 |
| **حوزه** | امنیت / API |
| **وضعیت موجود** | Rate Limiting در سطح API (Middleware) تعریف نشده است. فقط OTP ۵ تلاش در حافظه وجود دارد. login و register بدون محدودیت global در repeated است. |
| **نیازمندی مرتبط** | NFR-SEC-007 |
| **مدرک** | `Presentations/Api/Program.cs` (بدون Rate Limiting middleware) |
| **اثر کسب‌وکار** | حمله brute force به رمز/OTP،$，ゆ겹서비سDoS. |
| **ریسک** | غصب حساب،توقف سرویس، 먹튀 از کوپن. |
| **شدت** | Medium |
| **اولویت** | Should Have |
| **راه‌حل پیشنهادی** | اضافه کردن Middleware Rate Limiting (در ASP.NET Core 10) با политика per-IP / per-user برای endpointهای حساس. |
| **تصمیم‌های مورد نیاز** | DEC-SEC-001 (محدودیت تعداد درخواست) |

---

### GAP-011 — Audit Trail (ثبت عملیات حساس)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-011 |
| **حوزه** | امنیت / حسابداری / انبار |
| **وضعیت موجود** | Domain Event برای `ProductCreated` و `PurchaseReceiptReceived` وجود دارد و `IDomainEventDispatcher` اجرا می‌شود. اما Audit Trail عمومی برای تغییرات قیمت، موجودی، وضعیت سفارش و دسترسی کارکنان با کاربر اعمال‌کننده و زمان دقیق وجود ندارد. |
| **نیازمندی مرتبط** | NFR-SEC-010 |
| **مدرک** | `Shared/Shared/Seedwork/Database/DomainEvents.cs`؛ `Services/Catalog/Catalog/Domain/Products/Events/ProductCreatedDomainEvent.cs` |
| **اثر کسب‌وکار** | عدم امکان پیاده‌سازی accountability برای کارکنان؛ مشکل در بررسی tangledzustandeänderungen. |
| **ریسک** | دسترسی غیرمجاز کارکنان، عدم ردیابی تغییرات حساس،困难 در استقصای fraud. |
| **شدت** | Medium |
| **اولویت** | Should Have |
| **راه‌حل پیشنهادی** | جدول `AuditLog` (Entity, EntityId, Action, OldValue, NewValue, UserId, OccurredAt) و ثبت خودکار در SaveChanges. |
| **تصمیم‌های مورد نیاز** | DEC-AUD-001 (ح feldهای حساس)، DEC-AUD-002 (مدت نگهداری لاگ) |

---

### GAP-012 — مشخصات مواد غذایی (SKU, Barcode, Batch, Expiry)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-012 |
| **حوزه** | کاتالوگ / مواد غذایی |
| **شناسه شکاف** | GAP-012 |
| **حوزه** | کاتالوگ / مواد غذایی |
| **وضعیت موجود** | محصول نام، توضیح، تصویر، تگ دارد. هیچ SKU، بارکد، سری/باتچ (Batch/Lot) و تاریخ انقضا وجود ندارد. |
| **نیازمندی مرتبط** | DEC-CAT-001 |
| **مدرک** | `Services/Catalog/Catalog/Domain/Products/Product.cs` (بدون SKU/Barcode/Expiry) |
| **اثر کسب‌okes** | عدم ردیابی مواد غذایی، مشکل در فراخوان (Recall) و مدیریت انقضا، عدم conform با neomacمواد غذایی. |
| **ریسک** | فروش کالا منقضی‌شده، مشکل در backbone، نقض neomac. |
| **شدت** | Medium |
| **اولویت** | Could Have |
| **راه‌حل پیشنهادی** | افزودن فیلدهای `SKU`, `Barcode`, `BatchNumber`, `ExpiryDate` به Product یا Aggregate جداگانه `ProductBatch`. |
| **تصمیم‌های مورد نیاز** | DEC-LEGAL-001 (قوانین مواد غذایی)، DEC-CAT-001 (افزودن فیلدها) |

---

### GAP-013 — reviewed؟ (محتوای‌های ناقص)
| فیلد | مقدار |
|---|---|
| **شناسه شکاف** | GAP-013 |
| **حوزه** | سفارش / UI |
| **وضعیت موجود** | `OrderLine.DiscountPercent` مقدار درصدی است اما مبلغ تخفیف ثابت (Fixed Amount) در سطح سطر سفارش پشتیبانی نمی‌شود. |
| **نیازمندی مرتبط** | FR-ORD-001 |
| **مدرک** | `Services/Orders/Orders/Domain/Orders/Entities/OrderLine.cs` |
| **اثر کسب‌okes** | التخفیف مبلغ ثابت در سفارش اعمال نمی‌شود. |
| **ریسک** | مغایرت تخفیف Catalog و سفارش. |
| **شدت** | Low |
| **اولویت** | Could Have |

---

## Özet Table: شدت و اولویت

| شناسه | شدت | اولویت | مالک پیشنهادی |
|---|---|---|---|
| GAP-001 | Critical | Must Have | توسعه + payments |
| GAP-002 | Critical | Must Have |عملياتی + توسعه |
| GAP-003 | Critical | Must Have | مالی + توسعه |
| GAP-006 | Critical | Must Have | توسعه + صاحب کسب‌وکار |
| GAP-004 | High | Could Have | POS / فروش حضوری |
| GAP-005 | High | Should Have | عملیات انبار |
| GAP-008 | High | Should Have | توسعه +售後の |
| GAP-009 | High | Could Have | DevOps |
| GAP-007 | Medium | Should Have | توسعه + SMS |
| GAP-010 | Medium | Should Have | امنیت |
| GAP-011 | Medium | Should Have | توسعه + audit |
| GAP-012 | Medium | Could Have | توسعه + حقوقی |
| GAP-013 | Low | Could Have | توسعه |
