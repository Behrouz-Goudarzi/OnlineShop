# Checkout and payment — challenge scenarios

## Normal flow

1. Customer confirms the address, shipping method and delivery slot.
2. `POST /api/orders` creates the order in `PendingPayment` and reserves stock (D-05).
3. `POST /api/payments/checkout` starts a transaction and returns the gateway redirect.
4. The gateway redirects back to `POST /api/payments/callback`.
5. The callback verifies signature and amount, marks the transaction `Success`, and moves the order to `Paid`.
6. Inventory consumes the reservation; accounting posts the sale.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Gateway timeout or user closes the tab | Order stuck in `PendingPayment` forever | A verify job polls pending transactions and expires the order after the reservation window | `202` `payment.pending` | «پرداخت شما تأیید نشد؛ می‌توانید دوباره تلاش کنید.» | Reservation released, order `Expired` | `T-PAY-001` | Open |
| Double click on pay | Two gateway transactions | `Idempotency-Key` required on payment start (D-15) | `200` (same result) | — | Second call returns the first redirect | `T-PAY-002` | Open |
| Browser back after a successful payment | Second payment attempt | Order already `Paid`; a new payment start is rejected | `409` `payment.order_already_paid` | «این سفارش قبلاً پرداخت شده است.» | None | `T-PAY-003` | Open |
| Callback arrives twice | Double fulfilment | Callback is idempotent by transaction id | `200` (same result) | — | Second callback is a no-op | `T-PAY-004` | Open |
| Callback arrives out of order | Older status overwrites newer | Transaction status only moves forward | `200` (ignored) | — | Stale callback recorded as ignored | `T-PAY-005` | Open |
| Callback with wrong amount | Underpayment accepted | Amount is compared to the order total | `422` `payment.amount_mismatch` | «مبلغ پرداخت با سفارش هم‌خوان نیست.» | Transaction flagged for manual review | `T-PAY-006` | Open |
| Callback with wrong signature | Forged payment | Signature verified before any state change | `401` `payment.invalid_signature` | — | Rejected, logged without PII | `T-PAY-007` | Open |
| Callback for an expired order | Paid but unfulfillable | D-08 late-payment rule | `200` + `payment.late_accepted` | «پرداخت ثبت شد؛ سفارش در حال بررسی است.» | Fulfil or refund within the configured window | `T-PAY-008` | Open |
| Payment succeeded but no callback ever arrives | Paid customer, unpaid order | Verify job reconciles with the gateway | `200` | — | Order moves to `Paid` from the verify result | `T-PAY-009` | Open |
| Customer pays twice for one order | Double charge | Second successful transaction triggers an automatic refund | `200` + `payment.duplicate_refunded` | «پرداخت تکراری به‌صورت خودکار بازگشت داده شد.» | Refund transaction created | `T-PAY-010` | Open |
| Gateway is down | No way to pay | Offer the next enabled gateway; otherwise keep the order awaiting payment with a pay-later link | `503` `payment.gateway_unavailable` | «درگاه در دسترس نیست؛ لینک پرداخت برای شما نگه داشته شد.» | Order stays `PendingPayment` until expiry | `T-PAY-011` | Open |
| Wallet + gateway split, second part fails | Wallet debited without an order | Wallet debit and order confirmation share one transaction; failure rolls the wallet back | `409` `payment.split_failed` | «پرداخت تکمیل نشد؛ مبلغ کیف پول برگشت داده شد.» | Wallet reversal entry | `T-PAY-012` | Open |
| Gift card insufficient balance or used twice concurrently | Negative balance | Balance decrement is conditional and atomic | `409` `wallet.insufficient_balance` | «موجودی کارت هدیه کافی نیست.» | One request wins | `T-PAY-013` | Open |
| Address outside the delivery area, invalid postal code, missing receiver phone | Undeliverable order | Address validation endpoint checks zone coverage and postal format | `422` `shipping.address_invalid` | «کد پستی معتبر نیست» / «به این منطقه ارسال نداریم.» | Block checkout until fixed | `T-CHK-001` | Open |
| Delivery slot full, or becomes full during checkout | Overbooked slot | Slot capacity is reserved at order creation with a conditional update | `409` `shipping.slot_full` | «این بازهٔ تحویل پر شد؛ بازهٔ دیگری انتخاب کنید.» | Slot list refreshed | `T-CHK-002` | Partial (capacity exists, no atomic guard test) |
| Guest checkout not implemented but the UI shows the form | Guest cannot order | Order creation requires `CustomerOrBackOffice` | `401` | «برای ثبت سفارش وارد شوید.» | Redirect to login, cart preserved | `T-CHK-003` | Covered by policy |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Checkout conversion | paid orders ÷ checkout starts | dashboard (`screen: —`) |
| Payment failure rate | failed transactions ÷ started transactions | payments (`screen: —`) |
| Average payment attempts per order | transactions ÷ paid orders | payments (`screen: —`) |
| Time to pay | median(callback time − checkout start) | payments (`screen: —`) |
