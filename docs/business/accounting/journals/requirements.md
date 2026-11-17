#### ۴.۴.7 حسابداری (Accounting)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreateJournalEntry | `...Features/Journals/Commands/CreateJournalEntry/...` | سند دوطرفه (Debit/Credit، Validate تساوی در Post) |
| GetTrialBalance | `...Queries/GetTrialBalance/...` | تراز آزمایشی |

**مدل حسابداری**: `Account` (Code, Name, Type, ParentId - hiérarchique). `JournalEntry` (DateOnly, Description, Status: Draft/Posted). `JournalLine` (AccountId, Debit, Credit). `JournalEntry.Post()` validate Debit == Credit.

**نکته مهم**: لینک سفارش→سند حسابداری وجود ندارد. فاکتور فروش وجود ندارد. bottlesnack.

### ۶.۱۶ ثبت فاکتور و آثار مالی فروش
- **وضعیت فعلی**: Accounting doublet-entry وجود دارد، اما لینک سفارش→فاکتور→سند غایب است.

### ۷.۷ حسابداری (FR-FIN)

**FR-FIN-002 | سند دوطرفه (Journal Entry)**
- **بیان**: سیستم باید سند容어 معتبر با Debit/Credit و Validate تساوی در زمان Post را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `JournalEntry`, `JournalLine`, `JournalEntry.Post`.

**FR-FIN-003 | تراز آزمایشی (Trial Balance)**
- **بیان**: سیستم باید تراز آزمایشی را گزارش دهد.
- **وضعیت**: Implemented.
- **منبع**: `GetTrialBalanceEndpoint`.

**FR-FIN-004 | فاکتور فروش و لینک به سفارش**
- **بیان**: سیستم باید فاکتور فروش ایجاد کرده و به سفارش و سند حسابداری لینک کند.
- **وضعیت**: Missing.
- **اولویت**: Must Have (برای производный حسابداری کامل).

**FR-FIN-005 | محاسبه بهای تمام‌شده (COGS)**
- **بیان**: سیستم باید بهای تمام‌شده کالای فروش‌رفته را بر اساس ridges خرید محاسبه کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.

**DEC-FIN-001 (تصمیم باز)**: آیا سطح حسابداری Operational Report است یا Double Entry GL کامل؟ (فعلاً Journal doublet-entry وجود دارد اما لینک سفارش غایب است)
