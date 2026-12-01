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
| Gateway timeout or user closes the tab | Order stuck in `PendingPayment` forever | A verify job polls pending transactions and expires the order after the reservation window | `202` `payment.pending` | «پرداخت شما تأیید نشد؛ می‌توانید دوباره تلاش کنید.» | Reservation released, order `Expired` | `T-PAY-001` | Partial (the verify worker fails a payment after `Payments:AbandonAfterMinutes`; probe `P-PAY-22`) |
| Double click on pay | Two gateway transactions | `Idempotency-Key` required on payment start (D-15) | `200` (same result) | — | Second call returns the first redirect | `T-PAY-002` | Covered (`ParallelPaymentTests.A_second_payment_for_the_same_order_is_refunded_to_the_wallet`: two transactions, one settlement, the extra refunded) |
| Browser back after a successful payment | Second payment attempt | Order already `Paid`; a new payment start is rejected | `409` `payment.order_already_paid` | «این سفارش قبلاً پرداخت شده است.» | None | `T-PAY-003` | Partial (`POST /api/payments/checkout` answers 409 when the order is no longer payable) |
| Callback arrives twice | Double fulfilment | Callback is idempotent by transaction id | `200` (same result) | — | Second callback is a no-op | `T-PAY-004` | Covered (`P-PAY-08`: `alreadySettled:true`) |
| Callback arrives out of order | Older status overwrites newer | Transaction status only moves forward | `200` (ignored) | — | Stale callback recorded as ignored | `T-PAY-005` | Partial (a settled transaction ignores later callbacks; the audit row records `duplicate:already-settled`) |
| Callback with wrong amount | Underpayment accepted | Amount is compared to the order total | `422` `payment.amount_mismatch` | «مبلغ پرداخت با سفارش هم‌خوان نیست.» | Transaction flagged for manual review | `T-PAY-006` | Partial (`MarkPaidAsync` rejects a mismatched amount with 409; no distinct `payment.amount_mismatch` code yet) |
| Callback with wrong signature | Forged payment | Signature verified before any state change | `401` `payment.invalid_signature` | — | Rejected, logged without PII | `T-PAY-007` | Covered (`P-PAY-04`: forged signature rejected before any state change, audit row `rejected:bad-signature`) |
| Callback for an expired order | Paid but unfulfillable | D-08 late-payment rule | `200` + `payment.late_accepted` | «پرداخت ثبت شد؛ سفارش در حال بررسی است.» | Fulfil or refund within the configured window | `T-PAY-008` | Open |
| Payment succeeded but no callback ever arrives | Paid customer, unpaid order | Verify job reconciles with the gateway | `200` | — | Order moves to `Paid` from the verify result | `T-PAY-009` | Partial (`PaymentVerificationWorker` and `POST /api/payments/verify-pending` exist; `P-PAY-22`) |
| Customer pays twice for one order | Double charge | Second successful transaction triggers an automatic refund | `200` + `payment.duplicate_refunded` | «پرداخت تکراری به‌صورت خودکار بازگشت داده شد.» | Refund transaction created | `T-PAY-010` | Covered (`P-PAY-09`: `overpaid:true` plus an automatic wallet refund, `P-PAY-11`) |
| Gateway is down | No way to pay | Offer the next enabled gateway; otherwise keep the order awaiting payment with a pay-later link | `503` `payment.gateway_unavailable` | «درگاه موقتاً در دسترس نیست؛ کمی بعد دوباره تلاش کنید.» | Order stays `PendingPayment` until expiry | `T-PAY-011` | Partial (`ParallelPaymentTests.An_unavailable_gateway_keeps_the_order_payable_without_creating_a_transaction` verifies a stable 503 and no transaction; selecting another enabled gateway or returning a pay-later link remains open) |
| Wallet + gateway split, second part fails | Wallet debited without an order | Wallet debit and order confirmation share one transaction; failure rolls the wallet back | `409` `payment.split_failed` | «پرداخت تکمیل نشد؛ مبلغ کیف پول برگشت داده شد.» | Wallet reversal entry | `T-PAY-012` | Open |
| Gift card insufficient balance or used twice concurrently | Negative balance | Balance decrement is conditional and atomic | `409` `wallet.insufficient_balance` | «موجودی کارت هدیه کافی نیست.» | One request wins | `T-PAY-013` | Covered (`ParallelWalletGiftCardTests.Two_orders_cannot_both_spend_the_same_gift_card_balance` and `Neither_a_wallet_nor_a_gift_card_can_go_negative`) |
| Address outside the delivery area, invalid postal code, missing receiver phone | Undeliverable order | The address book and the guest form apply the same rules (11-digit phone, 10-digit postal code, Persian digits folded), and `GET /api/shipping/options` refuses a city no zone serves | `422` `shipping.out_of_area`, `400` `shipping.address_invalid` | «کد پستی معتبر نیست» / «به این منطقه ارسال نداریم.» | Block checkout until fixed | `T-CHK-001` | Partial (probes `P-CHK-03`, `P-CHK-06`, `P-CHK-36`; automation lands in §13) |
| Delivery slot full, or becomes full during checkout | Overbooked slot | The place is taken with a conditional update (`WHERE Reserved < Capacity`) at order creation and released on cancel or expiry (D-32) | `409` `shipping.slot_full` | «این بازهٔ تحویل پر شد؛ بازهٔ دیگری انتخاب کنید.» | Slot list refreshed; the loser retries with another slot | `T-CHK-002` | Covered (`ParallelSlotCapacityTests.A_delivery_slot_is_never_overbooked`: twenty concurrent orders on a capacity-1 slot, three repetitions) |
| Guest checkout not implemented but the UI shows the form | Guest cannot order | `POST /api/checkout/guest-orders` accepts an inline address and writes an ownerless order (D-34); the signed-in path stays behind `CustomerOrBackOffice` | `201`; `404` when an anonymous caller pays a customer's order | «برای پیگیری این سفارش با پشتیبانی در ارتباط باشید.» | Guest pays through the same gateway; a customer's order is never reachable anonymously | `T-CHK-003` | Partial (probes `P-CHK-33`…`P-CHK-35`; the policy half is covered, the guest half lands in §13) |
| A customer opens or edits another customer's address | Address leak, order shipped to a stranger | Every address read and write takes the owner from the token (D-31); the checkout body never carries an owner | `404` | «موردی با این مشخصات پیدا نشد.» | None needed; the request is refused before any read | `T-CHK-004` | Covered (`IdorAndMassAssignmentTests.A_customer_cannot_touch_another_customers_address`) |
| A warehouse account opens the address book | Staff writes a shopper's address | The address book requires `Customer`, `Admin` or `BackOffice` (D-35) | `403` | «دسترسی به این بخش برای حساب شما مجاز نیست.» | None | `T-CHK-005` | Covered (`AuthorizationMatrixTests.Every_endpoint_enforces_its_policy` (warehouse role on the address book)) |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Checkout conversion | paid orders ÷ checkout starts | dashboard (`screen: —`) |
| Payment failure rate | failed transactions ÷ started transactions | payments (`screen: —`) |
| Average payment attempts per order | transactions ÷ paid orders | payments (`screen: —`) |
| Time to pay | median(callback time − checkout start) | payments (`screen: —`) |
