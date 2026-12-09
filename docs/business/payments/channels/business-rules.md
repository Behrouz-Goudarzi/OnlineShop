## فصل ۸: قواعد کسب‌وکار (BR)

هر قاعده با شناسه، حوزه، بیان، منبع کد و状ità پیاده‌سازی تعریف شده است.

| شناسه | حوزه | بیان | منبع | وضعیت |
|---|---|---|---|---|
| BR-PAY-001 | پرداخت | PaymentChannelKind ∈ {OnlineGateway, PosCash, PosWelfare}. | `PaymentChannelKind` | Implemented |
| BR-PAY-002 | آغاز پرداخت | کلید Idempotency در شروع پرداخت اختیاری است؛ درخواست بدون کلید رفتار سازگار فعلی را حفظ می‌کند و تضمین جلوگیری از تکرار نمی‌گیرد. | `StartPaymentEndpoint` | Implemented |
| BR-PAY-003 | آغاز پرداخت | کلید یکسان برای همان سفارش و همان کانال/مبلغ/واحد، همان تلاش و نتیجه را بازمی‌گرداند؛ استفادهٔ دوباره با قصد متفاوت تعارض دارد. | `PaymentStartAttempt`, `StartPaymentEndpoint` | Implemented |
| BR-PAY-004 | آغاز پرداخت | کلید متفاوت هنگام فعال‌بودن تلاش دیگری برای سفارش، پاسخ PAYMENT_IN_PROGRESS می‌گیرد و به نشانی پرداخت تلاش قبلی هدایت نمی‌شود؛ درخواست بی‌کلید همچنان تلاش فعال سازگار را بازمی‌گرداند. | `StartPaymentEndpoint` | Implemented |
| BR-PAY-005 | نتیجهٔ پرداخت | پاسخ قطعی همان کلید، از جمله رد قطعی یا وضعیت نهایی پرداخت، بدون شروع دوبارهٔ درگاه بازپخش می‌شود؛ نتیجهٔ callback فقط intent متناظر با PaymentId را پایان می‌دهد. | `StartPaymentEndpoint`, `ConfirmPaymentEndpoint` | Implemented |

## ۶.۶–۶.۸ جریان، بازیابی و callback

پرداخت موفق از `StartPaymentEndpoint`، callback در `ConfirmPaymentEndpoint` و تأیید مجدد از `PaymentVerificationWorker` عبور می‌کند. توکن درگاه unique است و ایندکس `(OrderId, Status)` برای تراکنش وجود دارد. قفل application به‌ازای سفارش در Payments و قفل سفارش در Orders مستقل‌اند؛ دو ماژول transaction اتمیک مشترک ندارند. شناسهٔ `SettledPaymentTransactionId` در Orders مرجع پایدار attribution است و callback یا worker می‌تواند همان تراکنش را پس از شکست ذخیرهٔ نتیجهٔ Payments replay کند. این سازوکار recovery-based است و تضمین commit مشترک بین ماژول‌ها نمی‌دهد.

نتیجهٔ retry با شرط بر وضعیت، شمارندهٔ retry و `NextVerificationAtUtc` ذخیره می‌شود تا workerهای هم‌زمان وضعیت تازه را بازنویسی نکنند. شروع پرداخت با idempotency key یکتا در محدودهٔ سفارش است. این قواعد با `ParallelPaymentTests` و `PaymentVerificationRetryPersistenceTests` پوشش داده شده‌اند؛ جزئیات مسیرها در `requirements.md` و `traceability.md` ثبت است.
