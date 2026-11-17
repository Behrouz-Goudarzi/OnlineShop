#### ۴.۴.2 انبار (Inventory)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| GetStockBalances | `...Features/Stock/Queries/GetStockBalances/...` | موجودی انبار |
| GetStockLedger | `...Features/Stock/Queries/GetStockLedger/...` | دفتر حقوق انبار (StockLedgerEntry) |

**مدل انبار**: `StockLedgerEntry` immutable با signedQuantity (مثبت=ورودی، منفی=خروجی)، `StockMovementKind` (PurchaseReceipt, RetailSale, TransferOut, TransferIn, Adjustment). `InventoryQuantity` (base unit: piece یا gram). `Money` (ISO4217 3 کاراکتر، 4 رقم اعشار).

**نکات مهم**:
- **بدون رزرو موجودی** در زمان سفارش.
- **بدون نقطه سفارش / حداقل موجودی**.
- `StockMovementKind.RetailSale` تعریف شده اما هیچ workflow فروش حضوری برای ثبت آن وجود ندارد.

### ۶.۳ ورود کالا به انبار (رسید خرید)
- **بازیگر**: اپراتور انبار / torsh購
- **پیش‌شرط**: محل نگهداری (StockLocation) و تأمین‌کننده (Supplier) موجود باشند.
- **جریان اصلی**:
  1. رسید خرید (PurchaseReceipt) در وضعیت Draft ایجاد می‌شود.
  2. سطرهای رسید اضافه می‌شوند (محصول، مقدار، هزینه واحد، ارز ISO4217).
  3. رسید دریافت (Receive) می‌شود → وضعیت Received.
  4. رویداد `PurchaseReceiptReceivedDomainEvent` منتشر می‌شود.
  5. سطرهای StockLedgerEntry با Quantity مثبت (Inbound) ثبت می‌شوند.
- **خطا**: رسید بدون سطر → 400؛ زمان دریافت قبل از زمان خرید → 400.
- **تغییر موجودی**: StockLedgerEntry ثبت می‌شود، موجودی فیزیکی افزایش می‌یابد.
- **آثار مالی**: هزینه خرید (UnitCost * Quantity) در سطر رسید ثبت می‌شود، اما سند حسابداری خودکار ایجاد نمی‌شود.

### ۶.۹ رزرو و آزادسازی موجودی
- **وضعیت فعلی**: غایب (بدون Reservation).
- **جریان پیشنهادی (To-Be)**:
  1. پس از پرداخت موفق، موجودی قابل فروش (Sellable) کاهش می‌یابد.
  2. در صورت لغو سفارش، موجودی آزاد می‌شود.
  3. StockMovementKind.RetailSale یا StockMovementKind.SaleOutRegister می‌شود.

### ۶.۱۰ برداشت کالا و بسته‌بندی (Pick & Pack)
- **وضعیت فعلی**: غایب (بدون workflow بسته‌بندی و وزن واقعی).
- **جریان پیشنهادی (To-Be)**:
  1. اپراتور انبار اقلام سفارش را جمع‌آوری می‌کند.
  2. وزن واقعی در ترازو ثبت می‌شود.
  3. تفاوت وزن درخواستی و وزن واقعی محاسبه می‌شود.
  4. اگر اختلاف در حد تحمل باشد، سفارش بسته‌بندی شده و می فرستد.
  5. اگر اختلاف بیشتر باشد، تأیید مشتری یا بازپرداخت مابه‌التفاوت نیاز است.

### ۶.۱۵ فروش حضوری و ثبت خروج کالا
- **وضعیت فعلی**: StockMovementKind.RetailSale تعریف شده است، اما UI/Workflow فروش حضوری (POS) وجود ندارد.

### ۶.۱۷ اصلاح موجودی و ثبت دلیل
- **جریان فعلی**: StockMovementKind.Adjustment تعریف شده است، اما endpoint/api برای اصلاح موجودی با دلیل در Inventory Features مشاهده نشد (فقط Query موجود). plausible در BackOfficeInventory وجود دارد اما کد backend برای adjust غایب است.

### ۷.۵ انبار (FR-INV)

**FR-INV-001 | مدیریت محل نگهداری**
- **بیان**: سیستم باید محل‌های انبار (StockLocation) با نوع (فروشخانه/منزل/انبار) و آدرس را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `StockLocation`, `CreateStockLocation`.

**FR-INV-002 | تأمین‌کننده**
- **بیان**: سیستم باید تأمین‌کنندگان با نوع (بانکدار/تولیدکننده/توزیع‌کننده) را مدیریت کند.
- **وضعیت**: Implemented.
- **منبع**: `Supplier`.

**FR-INV-003 | رسید خرید**
- **بیان**: سیستم باید رسید خرید با فاکتور، تأمین‌کننده، مقصد و سطرها (محصول، مقدار، هزینه واحد، ارز) را ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `PurchaseReceipt`, `PurchaseReceiptLine`.

**FR-INV-004 | دریافت رسید و ثبت LEFT entered存**
- **بیان**: سیستم باید عند دریافت رسید، سطرهای StockLedgerEntry (Inbound) ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `ReceivePurchaseReceipt`, `PurchaseReceiptReceivedDomainEvent`.

**FR-INV-005 | دفتر حقوق انبار (Stock Ledger)**
- **بیان**: سیستم باید هر ورودی/خروجی انبار را به عنوان سطر Immutable با signedQuantity ثبت کند.
- **وضعیت**: Implemented.
- **منبع**: `StockLedgerEntry`, `StockMovementKind`.

**FR-INV-006 | بررسی موجودی در زمان سفارش**
- **بیان**: سیستم باید قبل از Confirm سفارش، موجودی کافی را بررسی کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have.
- **ریسک**: فروش بیش از موجودی (overselling).

**FR-INV-007 | رزرو و آزادسازی موجودی**
- **بیان**: سیستم باید پس از پرداخت موفق، موجودی را رزرو کرده و در صورت لغو، آزاد کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have.

**FR-INV-008 | اصلاح موجودی با دلیل**
- **بیان**: سیستم باید اصلاح موجودی (Adjustment) با ثبت دلیل را پشتیبانی کند.
- **وضعیت**: Partial (StockMovementKind.Adjustment تعریف شده، اما API adjustment غایب است).
- **اولویت**: Should Have.

**DEC-INV-001 (تصمیم باز)**: آیا رزرو موجودی سخت (سختاً قبل از پرداخت) یا نرم (در زمان بسته‌بندی) باشد؟
