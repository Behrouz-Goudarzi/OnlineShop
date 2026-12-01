# Scenario → test coverage map

Regenerated on 2026-12-01 from `docs/business/shared/challenges/*.md` after stocktake and PDF text
coverage were added. The status column in each challenge file is the source of truth;
this page is the summary, and the numbers below are counted from those files by
`docs/business/shared/traceability/README.md`'s rule: one scenario ID, one status.

| Area | Scenarios | Covered | Partial | Open |
| --- | --- | --- | --- | --- |
| accounting | 8 | 6 | 2 | 0 |
| catalog-content-shipping | 15 | 5 | 2 | 8 |
| checkout-and-payment | 18 | 8 | 8 | 2 |
| data-and-platform | 12 | 1 | 1 | 10 |
| identity-and-security | 14 | 10 | 0 | 4 |
| inventory-and-cart | 11 | 9 | 0 | 2 |
| orders-and-fulfilment | 9 | 6 | 2 | 1 |
| pricing-and-promotions | 10 | 5 | 3 | 2 |
| returns-and-refunds | 11 | 6 | 2 | 3 |
| loyalty-and-wallets | 12 | 3 | 9 | 0 |
| reports-and-privacy | 8 | 3 | 5 | 0 |
| **Total** | **128** | **62** | **34** | **32** |

The loyalty-and-wallets and reports-and-privacy areas, previously tracked only in work-package
probes, now have challenge tables and scenario IDs. Their status counts are included above.

## What "Covered" means here

A scenario is **Covered** only when a test with the listed ID exists and passes. Two suites count:
`Tests/Domain.Tests` (240 tests) and `Tests/Integration.Tests` (142 tests, real API in process
against LocalDB).

### Covered by the §13 integration suite

| Scenario | Test |
| --- | --- |
| `T-ACC-001` duplicate event | `ParallelPaymentTests.A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale` |
| `T-CHK-002` slot becomes full during checkout | `ParallelSlotCapacityTests.A_delivery_slot_is_never_overbooked` |
| `T-CHK-004` another customer's address | `IdorAndMassAssignmentTests.A_customer_cannot_touch_another_customers_address` |
| `T-CHK-005` warehouse account on the address book | `AuthorizationMatrixTests.Every_endpoint_enforces_its_policy` |
| `T-LOY-001` repeated wallet credit | `ParallelWalletGiftCardTests.A_repeated_wallet_credit_with_one_key_is_credited_once` |
| `T-LOY-002` wallet and gift-card balances cannot go negative | `ParallelWalletGiftCardTests.Neither_a_wallet_nor_a_gift_card_can_go_negative` |
| `T-LOY-003` concurrent gift-card spend | `ParallelWalletGiftCardTests.Two_orders_cannot_both_spend_the_same_gift_card_balance` |
| `T-DAT-006` Persian text and digit normalization | `PersianSearchIntegrationTests.Arabic_keyboard_letters_and_zwnj_match_a_persian_catalog_name`, `AddressNumberNormalizationTests.Persian_digits_in_phone_and_postal_code_are_stored_as_ascii_digits` |
| `T-CRT-003` tampered price | `IdorAndMassAssignmentTests.A_client_cannot_send_a_price_and_have_it_used`, `PricingQuoteTests.The_quote_uses_the_catalog_price_and_not_the_one_in_the_body` |
| `T-CRT-004` archived product at checkout | `PricingQuoteTests.An_order_for_an_unpublished_product_is_refused` |
| `T-INV-001` two buyers, the last unit | `ParallelInventoryTests.The_last_unit_is_sold_to_exactly_one_buyer`, `Stock_that_is_already_reserved_cannot_be_sold_again` |
| `T-INV-007` physical stock count | `ParallelInventoryTests.A_stocktake_records_the_system_count_and_posts_its_difference` |
| `T-REP-101` dashboard KPIs and comparison window | `DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window` |
| `T-REP-103` Persian dashboard CSV | `DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window` |
| `T-REP-105` customer denied dashboard access | `AuthorizationMatrixTests.Every_endpoint_enforces_its_policy` |
| `T-PAY-002` double click on pay | `ParallelPaymentTests.A_second_payment_for_the_same_order_is_refunded_to_the_wallet` |
| `T-PAY-013` gift card used twice at once | `ParallelWalletGiftCardTests.Two_orders_cannot_both_spend_the_same_gift_card_balance`, `Neither_a_wallet_nor_a_gift_card_can_go_negative` |
| `T-PRM-002` coupon expires or is disabled before pay | `ParallelCouponTests.An_expired_or_disabled_coupon_is_refused_at_order_time` |
| `T-PRM-009` two requests redeem the last coupon | `ParallelCouponTests.A_global_limit_is_never_exceeded_by_concurrent_payments`, `A_per_user_limit_holds_under_repeated_attempts` |
| `T-RET-007` double click on refund | `ParallelPaymentTests.Concurrent_refunds_never_refund_more_than_was_paid` |
| `T-SEC-001` IDOR on orders, addresses, wallet, returns | `IdorAndMassAssignmentTests` |
| `T-SEC-002` mass assignment of price or owner | `IdorAndMassAssignmentTests.A_client_cannot_send_a_price_and_have_it_used`, `A_client_cannot_choose_the_owner_of_an_address` |
| `T-SEC-003` lower-privilege admin | `AuthorizationMatrixTests.Every_endpoint_enforces_its_policy`, `FrontendPermissionParityTests` |
| `T-SEC-006` admin impersonation | `ImpersonationTests.Impersonation_is_read_only_and_the_start_is_audited` |
| `T-SEC-007` upload signature and served-file policy | `ImageUploadSecurityTests.Rejects_svg_and_serves_an_accepted_image_with_browser_security_headers`; `ImageUploadPolicyTests` covers accepted types, size and signatures |
| `T-SEC-010` login lockout | `AccountLockoutTests.Five_wrong_passwords_lock_the_account_for_fifteen_minutes` |
| `T-IDN-004` refresh rotation and logout | `RefreshTokenReplayTests.Logout_revokes_the_refresh_token_and_access_tokens_expire_within_fifteen_minutes`, `RefreshTokenReplayTests.Reusing_a_rotated_refresh_token_revokes_the_entire_family` |
| `T-IDN-001` OTP brute force | `OtpRateLimitTests.Otp_verification_is_rate_limited_per_ip`, `OtpAttemptLimitTests.Otp_code_is_rejected_after_five_incorrect_attempts` |
| `T-SEC-009` refresh-token replay | `RefreshTokenReplayTests.Reusing_a_rotated_refresh_token_revokes_the_entire_family` |
| `T-SHP-002` slot capacity reached | `ParallelSlotCapacityTests.A_delivery_slot_is_never_overbooked` |

The same integration suite also checks the production API's restrictive CSP and configured CORS
origin (`SecurityHeadersTests`), and checks the paid-order dashboard comparison and its UTF-8 CSV export
(`DashboardReportTests`). These tests cover `T-REP-101` and `T-REP-103`.

### Covered before §13

- `T-ACC-003`, `T-ACC-004`, `T-ACC-006`, `T-ACC-007`, `T-ACC-008` — posting failure recorded and retried, the tax rate kept on the order line, a posting refused in a closed period, journal balance and immutability.
- `T-CAT-004` image upload policy; `T-CAT-006` story slide needs media.
- `T-SHP-003` slot end after start; `T-SHP-004` free-shipping threshold.
- `T-CRT-002` cart quantity min/max/increment.
- `T-CHK-003` order creation policy.
- `T-PRM-001` a price change is re-detected at quote; `T-PRM-003`, `T-PRM-004` totals and lines clamp at zero.
- `T-RET-001`, `T-RET-002`, `T-RET-003`, `T-RET-005`, `T-RET-006` — proportional refund, the seven-day window, non-returnable goods, a second refund refused, a refund over the paid amount.
- `T-INV-002`, `T-INV-004`, `T-INV-005`, `T-INV-006` — adjustment warnings, transfers, back-in-stock batching.
- `T-PAY-004` repeated callback; `T-PAY-007` forged signature; `T-PAY-010` double payment refunded.
- `T-ORD-003`, `T-ORD-008`, `T-FUL-001`, `T-FUL-004`, `T-FUL-005`, `T-FUL-006`, `T-FUL-007`, `T-FUL-008`.

## Why the remaining rows are Partial or Open

- **Partial** rows have the rule enforced in code and at least one probe or unit test, but no
  automated test asserts the whole path: `T-ACC-002`, `T-ACC-005`, `T-CNT-004`, `T-SHP-005`,
  `T-PAY-001`, `T-PAY-003`, `T-PAY-005`, `T-PAY-006`, `T-PAY-009`, `T-CHK-001`, `T-IDN-001`,
  `T-SEC-007`, `T-DAT-003`, `T-PRM-005`, `T-PRM-006`, `T-PRM-007`,
  `T-RET-004`, `T-RET-011`, `T-FUL-009`, `T-SHP-002`'s zone side,
  `T-PAY-011`'s gateway fallback or pay-later link, `T-LOY-004`–`T-LOY-012`,
  `T-REP-102`, `T-REP-104`, `T-REP-106`–`T-REP-108`.
- **Open** rows are a backlog, not a claim. The largest block is `data-and-platform` (10), where
  outbox delivery, N+1 detection, backup/restore and product-slug history have no test harness yet.
  `T-PAY-008` (late payment), `T-PAY-012` (wallet plus gateway split),
  `T-INV-003` (reservation expires during the redirect) and `T-ORD-006` (two admins, one order) are
  the business-critical Open items; each has a probe in `docs/analysis/probes/` that shows the
  current behaviour.

## Rule

No scenario may move from **Open** to **Covered** without a test that fails before the change and
passes after it. The ledger entry for that work package must name the scenario ID.
