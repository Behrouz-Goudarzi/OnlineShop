## ۴. پرداخت (FR-PAY)

| شناسه | منبع | قابلیت/فرآیند | مسیر فایل یا شواهد | معیار پذیرش | وضعیت پوشش | شکاف | وابستگی‌ها |
|---|---|---|---|---|---|---|---|
| FR-PAY-001 | Existing | تعریف کانال پرداخت | `PaymentChannel`, `CreatePaymentChannelHandler`, `PaymentChannelKind` | OnlineGateway/PosCash/PosWelfare با Provider | Implemented | — | Accounting (AccountingAccountId) |
| FR-PAY-002 | Existing | تراکنش و تسویهٔ پرداخت | `PaymentTransactionConfiguration` (unique Token, `(OrderId, Status)`), `PaymentStartAttempt`, `StartPaymentEndpoint`, `ConfirmPaymentEndpoint`, `PaymentVerificationWorker`, `OrderPaymentSettler` | ثبت تلاش/نتیجه و attribution پایدار سفارش؛ بازیابی با همان شناسه | Implemented | commit اتمیک مشترک Orders/Payments وجود ندارد | درگاه خارجی |
| FR-PAY-003 | Existing | Callback، replay و idempotency | unique indexes در `PaymentTransactionConfiguration` و `PaymentStartAttemptConfiguration`; قفل application سفارش در `ConfirmPaymentEndpoint` و worker; `ParallelPaymentTests` | callback تکراری همان تراکنش را دوباره تسویه نکند | Implemented | — | درگاه خارجی |
| FR-PAY-004 | Existing | استرداد کامل و جزئی | `RefundEndpoints`, `RefundService`, `RefundCompletionService`; `ParallelPaymentTests.A_partial_irr_gateway_refund_uses_the_persisted_amount_and_keeps_the_remaining_cap`, `A_second_payment_for_the_same_order_is_refunded_to_the_wallet`, `Repeating_a_refund_sequentially_with_the_same_key_returns_one_refund_and_one_credit` | مبلغ قابل استرداد و replay/idempotency استرداد رعایت شود | Implemented | — | درگاه/کیف پول |

## شواهد consistency و بازیابی

| ادعا | منبع کد یا تست |
|---|---|
| callback تکراری همان پرداخت یک بار attribution و فروش ایجاد می‌کند | `ParallelPaymentTests.A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale` |
| callback و worker هم‌زمان برای همان پرداخت یک attribution نگه می‌دارند | `ParallelPaymentTests.Callback_and_verification_worker_racing_the_same_payment_keep_one_orders_attribution` |
| دو شناسهٔ پرداخت متمایز نمی‌توانند هم‌زمان برندهٔ attribution یک سفارش شوند | `ParallelPaymentTests.Concurrent_distinct_payment_ids_cannot_both_win_orders_settlement_attribution` |
| شکست ذخیرهٔ نتیجهٔ Payments پس از commit سفارش با ثبت settlement gap گزارش می‌شود | `PaymentVerificationRetryPersistenceTests.Worker_logs_the_settlement_gap_when_payment_result_write_fails_after_orders_commit` |
| retryهای موقت به‌صورت پایدار و اتمیک ثبت می‌شوند | `PaymentVerificationRetryPersistenceTests.Transient_verification_retries_are_persisted_atomically_in_an_isolated_database` |
| retry فقط بر مبنای candidate هنوز جاری ذخیره می‌شود و نتیجه پس از cancellation هم commit می‌شود | `PaymentVerificationRetryPersistenceTests.A_known_gateway_result_is_committed_after_the_request_cancellation_token_is_cancelled` و شرط‌های concurrency در `PaymentVerificationWorker` |

Orders و Payments transaction مشترک ندارند؛ تضمین پیاده‌سازی recovery/replay با attribution پایدار Orders است.

---
