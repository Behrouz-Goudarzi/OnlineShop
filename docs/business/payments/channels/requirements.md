#### ۴.۴.5 پرداخت (Payments)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreatePaymentChannel | `...Features/Channels/Commands/CreatePaymentChannel/...` | POST `/api/payments/channels` |
| GetPaymentChannels | `...Queries/...` | لیست کانال‌ها |

**مدل پرداخت**: `PaymentChannel` با `PaymentChannelKind { OnlineGateway=1, PosCash=2, PosWelfare=3 }`. دارد `Provider`, `TerminalName`, `AccountingAccountId`.

**نکته بسیار مهم**: **Transaction پرداخت وجود ندارد**. نه Process، نه Callback، نه Transaction، نه Idempotency، نه استرداد. Order تنها `PaymentChannelId` را نگه می‌دارد.

### ۷.۴ پرداخت (FR-PAY)

**FR-PAY-001 | تعریف کانال پرداخت**
- **بیان**: سیستم باید تعریف کانال‌های پرداخت (OnlineGateway, PosCash, PosWelfare) با Provider و TerminalName و حساب حسابداری را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `PaymentChannel`, `CreatePaymentChannelHandler`.
- **اولویت**: Must Have (برای تعریف، نه برای Process).

**FR-PAY-002 | پردازش پرداخت اینترنتی (Transaction)**
- **بیان**: سیستم باید تراکنش پرداخت (مبلغ، وضعیت، شناسه درگاه، زمان) را ثبت و Manage کند.
- **وضعیت**: Missing.
- **منبع**: غایب (فقط PaymentChannel وجود دارد).
- **اولویت**: Must Have.
- **ریسک**: عدم پرداخت واقعی، عدم Idempotency Callback.

**FR-PAY-003 | Callback درگاه و Idempotency**
- **بیان**: سیستم باید Callback تکراری را تشخیص داده و دو بار عملیات را انجام ندهد.
- **وضعیت**: Missing.
- **اولویت**: Must Have.

**FR-PAY-004 | استرداد وجه (Refund)**
- **بیان**: سیستم باید استرداد کامل و جزئی وجه را پشتیبانی کند.
- **وضعیت**: Missing.
- **اولویت**: Should Have.
