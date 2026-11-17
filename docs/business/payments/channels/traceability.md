## ۴. پرداخت (FR-PAY)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-PAY-001 | Existing | تعریف کانال پرداخت | `PaymentChannel`, `CreatePaymentChannelHandler`, `PaymentChannelKind` | OnlineGateway/PosCash/PosWelfare با Provider | Implemented | — | Accounting (AccountingAccountId) |
| FR-PAY-002 | Missing | تراکنش پرداخت | — | PaymentTransaction با وضعیت/مبلغ/شناسه درگاه | Missing | GAP-001 | درگاه خارجی |
| FR-PAY-003 | Missing | Callback و Idempotency | — | Callback تکراری دو بار procesos شود | Missing | GAP-001 | درگاه خارجی |
| FR-PAY-004 | Missing | استرداد وجه | — | Refund کامل/جزئی | Missing | GAP-008 | — |

---
