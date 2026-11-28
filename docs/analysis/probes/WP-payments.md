# WP9 — Payments and refunds probes (2026-11-28)

Environment: Development, `http://localhost:5199`, one LocalDB database (`OnlineShop_Probe`), demo
users with `Aa@123456`. Fixtures created by the probes: accounting account `1010`, online gateway
channel `5f6c0ff8-2551-4d43-9dc7-014f93fda45b`, cash-on-delivery channel
`75637bce-0b4d-47ac-a518-827288479cd0`; product `8fd428d1-1e81-49a1-992d-ddbe8a2c61f8` (بلغور
`ce3d441d-20fa-4e2f-bb20-70230e3f702a`, پسته `a6837ecc-e19a-4dcf-aac3-a58b0ba0aab8`), zone
`9a3e7733-c9d2-410f-8b29-530e29bef5af`, method `408aadaf-33cc-4e70-9846-11caf8875c2a`.

Order `710f90c8-b342-4c6a-a23a-474eebddd695` (total 128,000) is the paid order used for the refund
probes. `Payments:CodMaxAmount` was set to `100000` for the COD probes.

## Callback hardening and audit

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-PAY-01 | `POST /api/orders` for a payable order | 201 `PendingPayment`, total 128,000 | 201 | Pass |
| P-PAY-02 | `POST /api/payments/checkout` | 200 with a signed redirect URL | 200, `token` + `sig` in the URL | Pass |
| P-PAY-03 | Second `checkout` for the same order before paying | 200, a second transaction | 200, different token | Pass |
| P-PAY-04 | `POST /api/payments/callback` with a forged signature | 400 | 400 «امضای بازگشت پرداخت معتبر نیست.» | Pass |
| P-PAY-05 | Callback with an unknown token | 404 | 404 | Pass |
| P-PAY-06 | Callback with no token | 400 | 400 «توکن پرداخت ارسال نشده است.» | Pass |
| P-PAY-07 | Callback with the correct signature | 200 `paid`, `alreadySettled:false` | 200, order settled | Pass |
| P-PAY-08 | Same callback again | 200 `alreadySettled:true` | 200 `alreadySettled:true` | Pass |
| P-PAY-09 | Callback for the second transaction of a paid order | 200 `overpaid:true`, money returned to the wallet | 200 `overpaid:true` | Pass |
| P-PAY-10 | `GET /api/payments/callbacks?orderId=…` | 200 with every callback and its outcome | 200, outcomes `overpaid:refunded`, `settled`, `duplicate:already-settled`, `rejected:bad-signature` | Pass |

## Refunds

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-PAY-11 | `GET /api/payments/refunds?orderId=…` | 200 with the auto overpayment refund | 200 | Pass |
| P-PAY-12/13 | Same endpoint anonymous / as customer | 401 / 403 | 401 / 403 | Pass |
| P-PAY-14 | `POST /api/payments/refunds` without `Idempotency-Key` | 400 | 400 | Pass |
| P-PAY-15 | `POST` as customer | 403 | 403 | Pass |
| P-PAY-16 | Wallet refund of 20,000 | 200 `Succeeded`, `wallet:<key>` | 200 | Pass |
| P-PAY-17 | Same key again | 200, the **same** refund id | 200, identical row | Pass |
| P-PAY-18 | Gateway refund of 10,000 | 200 `Succeeded`, `refund:<token>` | 200 | Pass |
| P-PAY-19 | Refund of 999,999 against 48,000 still refundable | 400 `payment.already_refunded` | 400 «A refund of 999999 exceeds the 48000.00 still refundable.» | Pass |
| P-PAY-20 | Refund of 0 | 400 `payment.refund_amount_invalid` | 400 | Pass |
| P-PAY-21 | Refund for an order with no successful payment | 409 `payment.not_paid` | 409 | Pass |
| P-PAY-22/23 | `POST /api/payments/verify-pending` admin / anonymous | 200 `{settled:0}` / 401 | 200 / 401 | Pass |
| P-PAY-24 | `GET /api/payments/refunds` (all) | 200, newest first | 200 | Pass |

## Cash on delivery (D-09)

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-PAY-25 | COD order at 56,200 with the ceiling at 100,000 | 201 | 201 `PendingPayment` | Pass |
| P-PAY-26 | COD order at 195,000 with the ceiling at 100,000 | 422 `payment.cod_limit` | 422 «پرداخت در محل برای سفارش‌های بالای سقف تعیین‌شده فعال نیست.» | Pass |

## Bugs found by running the API

1. `PaymentTransaction.CreatedAt` was unmapped, so the verification sweep threw
   `InvalidOperationException: Translation of member 'CreatedAt' … failed` every two minutes. Fixed by
   mapping `CreatedAt` and `SettledAt` (migration `20261128073759_MapPaymentTimestamps`).
2. `Refund.CreatedAt` was unmapped, so `GET /api/payments/refunds` answered 409 and a replayed refund
   came back with `createdAt: 0001-01-01`. Fixed by mapping `CreatedAt` and `PaymentTransactionId`
   (migration `20261128075238_MapRefundCreatedAt`).
3. `Guid? orderId` as a minimal-API parameter without a default is treated as **required**, so both
   new list endpoints answered 409 on a request that omitted the filter. Fixed with `= null`.
4. A body that cannot be read as JSON produced **500** with `server.unexpected`. `BadHttpRequestException`
   is now mapped to 400 `request.invalid`.

## Notes

- The wallet is a reference (`wallet:<idempotency-key>`) until §9 lands; the gateway refund is real
  against the simulated provider.
- The simulated gateway models a buyer who always completes, which is why `VerifyAsync` reports a
  minted token as paid. A real adapter replaces that method.
