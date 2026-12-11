### ۶.۶ پرداخت موفق
- **بازیگر**: مشتری + درگاه پرداخت
- **وضعیت فعلی**: پیاده‌سازی شده.
  1. `StartPaymentEndpoint` تلاش پرداخت را پیش از فراخوانی درگاه پایدار می‌کند؛ کلید idempotency در صورت ارسال، تلاش متناظر را بازپخش می‌کند.
  2. `ConfirmPaymentEndpoint` callback را اعتبارسنجی می‌کند و تحت قفل سفارش وضعیت را دوباره می‌خواند.
  3. `OrderPaymentSettler` شناسهٔ تراکنش تسویه‌شده را در Orders پایدار می‌کند؛ callback تکراری برای همان تراکنش replay می‌شود.
- **مرز consistency**: Payments با قفل application به‌ازای سفارش callback و worker را هماهنگ می‌کند و Orders قفل داخلی خود را دارد؛ این قفل‌ها transaction اتمیک مشترک میان دو ماژول نمی‌سازند. اگر ذخیرهٔ نتیجهٔ Payments پس از ثبت سفارش شکست بخورد، settlement gap ثبت می‌شود و callback یا worker با همان شناسهٔ پایدار سفارش، نتیجه را replay می‌کند. پرداخت متمایز برای سفارش تسویه‌شده، پرداخت دوم محسوب می‌شود.
- **شواهد**: `ParallelPaymentTests.A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale`, `Callback_and_verification_worker_racing_the_same_payment_keep_one_orders_attribution`, `Concurrent_distinct_payment_ids_cannot_both_win_orders_settlement_attribution`, و تست‌های fault-injection در `PaymentVerificationRetryPersistenceTests`.

### ۶.۷ پرداخت ناموفق و بازیابی عملیات
- **وضعیت فعلی**: تلاش‌ها و وضعیت تأیید پرداخت پایدار هستند. `PaymentVerificationWorker` نتیجهٔ قابل retry را فقط وقتی ذخیره می‌کند که status، شمارندهٔ retry و `NextVerificationAtUtc` هنوز با candidate خوانده‌شده برابر باشند؛ بدین‌ترتیب worker قدیمی وضعیت تازه را بازنویسی نمی‌کند. نتیجهٔ قطعی، تلاش را بدون شروع دوبارهٔ درگاه نهایی می‌کند.
- **شواهد**: `PaymentVerificationRetryPersistenceTests.Transient_verification_retries_are_persisted_atomically_in_an_isolated_database` و `A_known_gateway_result_is_committed_after_the_request_cancellation_token_is_cancelled`.

### ۶.۸ دریافت Callback تکراری درگاه (Idempotency)
- **وضعیت فعلی**: تکرار callback با unique بودن توکن درگاه و خواندن مجدد وضعیت تحت قفل application همان سفارش در Payments کنترل می‌شود. ایندکس `(OrderId, Status)` جست‌وجوی تراکنش‌های سفارش را پشتیبانی می‌کند. یک تراکنش نمی‌تواند بیش از یک بار به سفارش نسبت داده شود؛ تراکنش متفاوت برای همان سفارش، پرداخت متمایز است.
- **شواهد**: unique indexهای `PaymentTransactionConfiguration` و سناریوهای replay و رقابت در `ParallelPaymentTests`.
