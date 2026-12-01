# WP13 — Wallet, gift cards, loyalty, referral and abandoned carts (2026-11-28)

Environment: Development, `http://localhost:5199`, LocalDB `OnlineShop_Probe`, demo users with
`Aa@123456`. Fixtures reused from WP12: zone `3e2be0cf-…`, method `408aadaf-…`, online channel
`5f6c0ff8-…`, address `9bd90afa-…`, product آلو بخارا `e7ec8b1f-…`. The `Loyalty` connection string
defaulted to the orders database.

## Wallet

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-01 | `GET /api/wallet` as a customer with no movements | 200, balance 0 | 200, `balance: 0`, no rows | Pass |
| P-LOY-02 | `POST /api/admin/wallets/{id}/credit` 100,000 with a key | 200, balance 100,000 | 200, `balance: 100000` | Pass |
| P-LOY-03 | Same call, same key | the original result, one row | 200, balance still 100,000, one row | Pass |
| P-LOY-04 | `POST …/debit` 40,000 | 200, balance 60,000 | 200, `balance: 60000` | Pass |
| P-LOY-05 | `POST …/debit` 999,999 | 409 `wallet.insufficient_balance` | 409, Persian detail | Pass |
| P-LOY-06 | Credit without `Idempotency-Key` | 400 | 400 `request.invalid` | Pass |
| P-LOY-07 | Credit as a customer | 403 | 403 | Pass |
| P-LOY-08 | `GET /api/wallet` | the ledger, newest first | `-40000 OrderPayment`, `+100000 Refund` | Pass |
| P-LOY-09 | `GET /api/wallet` anonymous | 401 | 401 | Pass |
| P-LOY-10 | Ten concurrent 10,000 debits against a 60,000 balance | exactly six succeed, balance 0 | `[200×6, 409×4]`, balance 0 | Pass |
| P-LOY-23 | Admin credit after the fix | recorded as `ManualCredit` | `ManualCredit` | Pass |

## Gift cards

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-11 | `POST /api/admin/gift-cards` 50,000 | 201 with a readable code | 201 `GPAGCXYREWDM` | Pass |
| P-LOY-12 | `GET /api/gift-cards/{code}` | 200 | 200 | Pass |
| P-LOY-13 | Unknown code | 404 | 404 | Pass |
| P-LOY-14 | Redeem 20,000 | 200, balance 30,000 | 200, `balance: 30000` | Pass |
| P-LOY-15 | Redeem 20,000 with a new key | 200, balance 10,000 | 200, `balance: 10000` | Pass |
| P-LOY-16 | Repeat the previous call with the same key | 200, balance unchanged | 200, `balance: 10000` | Pass |
| P-LOY-17 | Redeem 99,999 | 409 `wallet.insufficient_balance` | 409 | Pass |
| P-LOY-18 | Six concurrent 10,000 spends against 30,000 | exactly three succeed | `[200, 409×5]` (10,000 had already been spent) | Pass |
| P-LOY-19 | Balance after the race | the sum of the successful spends | 0 | Pass |
| P-LOY-20 | `POST /api/admin/gift-cards/{id}/disable` | 200 | 200 | Pass |
| P-LOY-21/25 | Redeem a disabled card | 409 `giftcard.disabled` | 409 after the fix (was 400) | Pass |
| P-LOY-22 | `GET /api/admin/gift-cards` | 200 | 200, one card | Pass |

## Loyalty club

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-26 | `GET /api/loyalty` for a new customer | Bronze, 0 points, next tier Silver | Bronze, 0, `nextTierThreshold: 5000000` | Pass |
| P-LOY-33 | `POST /api/admin/loyalty/{id}/adjust` +150 | 200, points 150 | 200, `points: 150` | Pass |
| P-LOY-34 | `GET /api/loyalty` | 150 points | 150 | Pass |
| P-LOY-35 | Adjust −50 | 100 points | `points: 100` | Pass |
| P-LOY-45b | Pay a 390,000 order | +390 points, window spend 780,000 | 100 → 490 points, `windowSpend: 780000` | Pass |

## Referral

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-27 | `GET /api/referrals/me` | 200 with a fresh code | 200, `V4C432J6` | Pass |
| P-LOY-28 | A second customer claims the code | 200, `Pending` | 200, `{status: Pending, reward: 100}` | Pass |
| P-LOY-29 | The same customer claims again | 409 `referral.already_claimed` | 409 | Pass |
| P-LOY-30 | The inviter claims their own code | 409 `referral.self_referral` | 409 | Pass |
| P-LOY-31 | Claim an unknown code | 404 | 404 | Pass |
| P-LOY-32 | `GET /api/admin/referrals` | 200 | 200, two rows | Pass |
| P-LOY-46b | Referral state before the invitee pays | still pending | `pending: 2`, `rewarded: 0` | Pass |

## Abandoned carts

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-36 | `POST /api/abandoned-carts/activity` | 200 | 200 `{recorded: true}` | Pass |
| P-LOY-37 | `GET /api/admin/abandoned-carts` | one open cart | 1 row | Pass |
| P-LOY-38 | `GET /api/admin/abandoned-carts/report` | open 1, value 250,000 | `open: 1`, `openValue: 250000`, rate 0 | Pass |
| P-LOY-39 | `POST …/{id}/remind` | 200, one reminder | 200, `reminders: 1` | Pass |
| P-LOY-40 | Remind again immediately | 409 `abandoned.reminder_too_soon` | 409 | Pass |
| P-LOY-41 | The admin list as a customer | 403 | 403 | Pass |

## Money end to end

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-LOY-42 | Checkout order for 1,000 g | 201 | 201, total 390,000 | Pass |
| P-LOY-43 | `POST /api/payments/checkout` | 200 with a redirect | 200, redirect with `token` and `sig` | Pass |
| P-LOY-44b | `POST /api/payments/callback` with `signature` | 200 `paid` | 200, `status: paid` | Pass |
| P-LOY-47b | `POST /api/payments/refunds` 10,000 to the wallet | 200 `Succeeded` | 200, `reference: wallet:ref-…` | Pass |
| P-LOY-48b | `GET /api/wallet` after the refund | the balance grew by 10,000 | 5,000 → 15,000 | Pass |
| P-LOY-49b | Wallet ledger | a `Refund` row | `+10000 Refund`, `+5000 ManualCredit` | Pass |

These are the original manual probes. Automated scenario coverage, where present, is listed in
`docs/business/shared/challenges/loyalty-and-wallets.md` and the scenario-test map.
