## ۵. انبار (FR-INV)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-INV-001 | Existing | مدیریت محل نگهداری | `StockLocation`, `CreateStockLocation` | محل با نوع و آدرس | Implemented | — | — |
| FR-INV-002 | Existing | تأمین‌کننده | `Supplier` | تأمین‌کننده با نوع | Implemented | — | — |
| FR-INV-003 | Existing | رسید خرید | `PurchaseReceipt`, `PurchaseReceiptLine` | رسید با Invoice، Supplier، Lines، Currency ISO4217 | Implemented | — | — |
| FR-INV-004 | Existing | دریافت رسید و ثبت Ledger | `ReceivePurchaseReceipt`, `PurchaseReceiptReceivedDomainEvent` | StockLedgerEntry Inbound ثبت شود | Implemented | — | — |
| FR-INV-005 | Existing | دفتر حقوق انبار | `StockLedgerEntry`, `StockMovementKind` | SignedQuantity، Kind، OccurredAt، Reference | Implemented | — | — |
| FR-INV-006 | Missing | بررسی موجودی در زمان سفارش | — | قبل از Confirm، موجودی کافی باشد | Missing | GAP-002 | Orders |
| FR-INV-007 | Missing | رزرو و آزادسازی موجودی | — | پس از پرداخت رزرو، پس از لغو آزاد | Missing | GAP-002 | Orders, Payments |
| FR-INV-008 | Partial | اصلاح موجودی با دلیل | `StockMovementKind.Adjustment` تعریف شده، API Adjustment غایب | اصلاح با دلیل ثبت شود | Partial | GAP-INV-ADJUST | — |
| DEC-INV-001 | Proposed | سیاست رزرو سخت/نرم | — | تصمیم قطعی | Missing | DEC-INV-001 | — |

---
