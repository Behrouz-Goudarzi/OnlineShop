## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-INV-001 | انبار | signedQuantity نمی‌تواند ۰ باشد. | `StockLedgerEntry` ctor | Implemented |
| BR-INV-002 | انبار | wszystkie receipt lines باید同じ currency داشته باشند. | `PurchaseReceipt.AddLine` | Implemented |
| BR-INV-003 | انبار | زمان دریافت نمی‌تواند قبل از زمان خرید باشد. | `PurchaseReceipt.Receive` | Implemented |
