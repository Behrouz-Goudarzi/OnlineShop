## فصل ۱۴: گزارش‌ها و شاخص‌های کسب‌وکار

| گزارش | تعریف | منبع داده | فیلتر | نقش مجاز | وضعیت |
|---|---|---|---|---|---|
| تراز آزمایشی (Trial Balance) | مجموع Debit و Credit به حساب | Accounting.JournalLines | تاریخ، حساب | BackOffice | Implemented |
| فروش روزانه | المجموع سفارشات | Orders.Orders | تاریخ، وضعیت | BackOffice | Partial (فقط Order وجود دارد، گزارش UI Demo است) |
| موجودی انبار | StockLedgerEntry aggregation | Inventory.StockLedgerEntries | محصول، محل | BackOffice | Implemented (Query) |
| оборот کالا | فروش بر اساس محصول | OrderLines | دسته، تاریخ | BackOffice | Missing |
| گزارش تخفیف | استفاده از tiers | Catalog.DiscountPolicy | تاریخ | BackOffice | Missing |
| گزارش trägtواری | Reviewledger | — | — | — | Missing |

---
