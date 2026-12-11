#### ۴.۴.5 پرداخت (Payments)
| قابلیت | مسیر فایل | توضیح |
|---|---|---|
| CreatePaymentChannel | `...Features/Channels/Commands/CreatePaymentChannel/...` | POST `/api/payments/channels` |
| GetPaymentChannels | `...Queries/...` | لیست کانال‌ها |

**مدل پرداخت**: `PaymentChannel` با `PaymentChannelKind { OnlineGateway=1, PosCash=2, PosWelfare=3 }`. دارد `Provider`, `TerminalName`, `AccountingAccountId`.

**وضعیت فعلی**: پرداخت اینترنتی با `PaymentTransaction` و تلاش پایدار `PaymentStartAttempt` پیاده‌سازی شده است. توکن درگاه unique است؛ برای جست‌وجوی تراکنش‌ها ایندکس `(OrderId, Status)` وجود دارد. قفل application به‌ازای سفارش، پردازش هم‌زمان callback و worker را در Payments هماهنگ می‌کند؛ Orders نیز قفل داخلی خودش را دارد. سفارش شناسهٔ `SettledPaymentTransactionId` را به‌صورت پایدار و unique نگه می‌دارد. مرز consistency بین ماژول‌ها مبتنی بر بازیابی و replay است؛ commit اتمیک مشترک Orders و Payments وجود ندارد.

### ۷.۴ پرداخت (FR-PAY)

**FR-PAY-001 | تعریف کانال پرداخت**
- **بیان**: سیستم باید تعریف کانال‌های پرداخت (OnlineGateway, PosCash, PosWelfare) با Provider و TerminalName و حساب حسابداری را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `PaymentChannel`, `CreatePaymentChannelHandler`.
- **اولویت**: Must Have (برای تعریف، نه برای Process).

**FR-PAY-002 | پردازش پرداخت اینترنتی (Transaction)**
- **بیان**: سیستم باید تراکنش پرداخت (مبلغ، وضعیت، شناسه درگاه، زمان) را ثبت و Manage کند.
- **وضعیت**: Implemented.
- **منبع**: `PaymentTransaction`, `PaymentStartAttempt`, `StartPaymentEndpoint`, `ConfirmPaymentEndpoint`, `PaymentVerificationWorker`, `OrderPaymentSettler`.
- **اولویت**: Must Have.
- **یادداشت consistency**: نتیجهٔ سفارش و Payments در یک commit مشترک نوشته نمی‌شوند. `SettledPaymentTransactionId` در Orders ثبت پایدار دارد و callback/worker همان تراکنش را replay می‌کنند؛ در صورت شکست نوشتن نتیجهٔ Payments، فاصلهٔ تسویه ثبت و recovery انجام می‌شود. نتیجهٔ retry فقط وقتی ذخیره می‌شود که وضعیت، شمارنده و زمان retry هنوز با candidate خوانده‌شده برابر باشند.

**FR-PAY-003 | Callback درگاه و Idempotency**
- **بیان**: سیستم باید Callback تکراری را تشخیص داده و دو بار عملیات را انجام ندهد.
- **وضعیت**: Implemented.
- **منبع**: `ConfirmPaymentEndpoint`, `PaymentVerificationWorker`, قفل application به‌ازای سفارش، unique `PaymentTransaction.Token`, unique `PaymentStartAttempt(OrderId, IdempotencyKey)` و `ParallelPaymentTests`.
- **اولویت**: Must Have.

**FR-PAY-004 | استرداد وجه (Refund)**
- **بیان**: سیستم باید استرداد کامل و جزئی وجه را پشتیبانی کند.
- **وضعیت**: Implemented.
- **منبع**: `RefundEndpoints`, `RefundService`, `RefundCompletionService`; `ParallelPaymentTests.A_partial_irr_gateway_refund_uses_the_persisted_amount_and_keeps_the_remaining_cap`, `A_second_payment_for_the_same_order_is_refunded_to_the_wallet`, و `Repeating_a_refund_sequentially_with_the_same_key_returns_one_refund_and_one_credit`.
- **اولویت**: Should Have.
