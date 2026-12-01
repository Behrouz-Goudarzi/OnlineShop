# Loyalty, wallets and abandoned carts — challenge scenarios

Summary: 12 scenarios — 3 Covered, 9 Partial, 0 Open.

## Normal flow

1. A customer sees their wallet balance, gift cards, loyalty tier and referral code.
2. Wallet movements and gift-card redemptions are recorded with idempotency keys.
3. A successful paid order earns loyalty points and can complete a pending referral.
4. The back office reviews abandoned carts and sends reminders subject to the cooldown.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- |
| A wallet credit request is retried with the same key | Balance is credited twice | A repeated key returns the first movement | `200` | None; one ledger movement remains | `T-LOY-001` | Covered (`ParallelWalletGiftCardTests.A_repeated_wallet_credit_with_one_key_is_credited_once`) |
| Concurrent wallet debits or gift-card spends exceed the balance | Negative customer balance | Balance checks and decrement are atomic | `409` when funds are insufficient | Losing request leaves no debit | `T-LOY-002` | Covered (`ParallelWalletGiftCardTests.Neither_a_wallet_nor_a_gift_card_can_go_negative`) |
| Two orders spend the same gift-card balance | Card is overspent | Competing redemptions serialize against the remaining balance | `200` for the winner; `409` for losers | Unsuccessful redemptions do not reduce balance | `T-LOY-003` | Covered (`ParallelWalletGiftCardTests.Two_orders_cannot_both_spend_the_same_gift_card_balance`) |
| Wallet credit or debit is recorded | Balance changes without a useful ledger trail | Keep immutable, ordered movements for every balance change | `200` | Reconcile from the ledger | `T-LOY-004` | Partial (manual probes `P-LOY-02`, `P-LOY-04`, `P-LOY-08`) |
| A gift-card redemption is retried with the same key | A second debit is applied | Redemptions are idempotent by key | `200`, unchanged balance | Original redemption is returned | `T-LOY-005` | Partial (manual probes `P-LOY-14`–`P-LOY-16`) |
| A disabled gift card is redeemed | Customer spends a disabled card | Disabled cards cannot be redeemed | `409` `giftcard.disabled` | No balance change | `T-LOY-006` | Partial (manual probes `P-LOY-20`, `P-LOY-21/25`) |
| Staff manually adjusts wallet points | Adjustment is missing or misclassified | Require an idempotency key and record a `ManualCredit` movement | `200` | Ledger remains the source of balance | `T-LOY-007` | Partial (manual probes `P-LOY-06`, `P-LOY-23`, `P-LOY-33`–`P-LOY-35`) |
| A customer opens the loyalty screen or adjusts points | Tier or points are stale | Read the current tier and balance; constrain adjustments to staff | `200`; `403` for a customer adjustment | None | `T-LOY-008` | Partial (manual probes `P-LOY-26`, `P-LOY-33`–`P-LOY-35`) |
| An order is paid or refunded | Points or wallet balance are awarded at the wrong stage | Award order points after payment; credit wallet refunds once | `200` | Repeated callbacks do not repeat the movement | `T-LOY-009` | Partial (manual probes `P-LOY-45b`, `P-LOY-47b`–`P-LOY-49b`) |
| A referral code is claimed by its owner, reused, or unknown | Self-referral or duplicate reward | Reject self-referral, repeat claims and unknown codes | `409` for invalid claims; `404` for unknown code | No reward before the invitee pays | `T-LOY-010` | Partial (manual probes `P-LOY-27`–`P-LOY-32`, `P-LOY-46b`) |
| A guest abandons a cart | Staff cannot see the open cart or its value | Record activity and summarize open carts | `200` | None | `T-LOY-011` | Partial (manual probes `P-LOY-36`–`P-LOY-38`) |
| Staff sends repeated reminders or a customer reads the admin list | Spam or disclosure of another customer's cart | Apply a reminder cooldown and keep the admin list staff-only | `409` for an early reminder; `403` for a customer | No second reminder is sent | `T-LOY-012` | Partial (manual probes `P-LOY-39`–`P-LOY-41`) |
