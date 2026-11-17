## ۷. حسابداری (FR-FIN)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-FIN-001 | Existing | Chart of Accounts | `Account`, `AccountType` | حساب با کد، نام، نوع، والد | Implemented | — | — |
| FR-FIN-002 | Existing | سند دوطرفه | `JournalEntry`, `JournalLine`, `Post()` | Debit == Credit در Post | Implemented | — | — |
| FR-FIN-003 | Existing | تراز آزمایشی | `GetTrialBalanceEndpoint` | نمایش Debit/Credit بر حسب حساب | Implemented | — | — |
| FR-FIN-004 | Missing | فاکتور فروش و لینک سفارش | — | Invoice شماره، تاریخ، مبلغ، لینک Order | Missing | GAP-003 | Orders |
| FR-FIN-005 | Missing | بهای تمام‌شده (COGS) | — | Prosedure فاکتور ridge خرید | Missing | GAP-COGS | Inventory, Orders |
| DEC-FIN-001 | Proposed | سطح حسابداری | — | Operational vs Double Entry GL | Missing | DEC-FIN-001 | — |

---
