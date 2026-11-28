# Returns and refunds — challenge scenarios

## Normal flow

1. Customer opens the order and requests a return for specific lines with a reason and photos.
2. The request is checked against the window and the non-returnable categories (D-06).
3. Admin approves, the customer ships the goods back, admin inspects.
4. Refund is computed proportionally from what was paid (D-07) and credited to the wallet by default.
5. Stock is restocked when the goods are sellable; accounting posts a reversing entry.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Partial return of a discounted bundle or coupon order | Over-refund | Refund is proportional to the paid amount per line, after discounts (D-07) | `200` | «مبلغ بازگشتی بر اساس مبلغ پرداختی محاسبه شد.» | Line-level refund record | `T-RET-001` | Covered |
| Return after the 7-day window | Late return accepted | Window is enforced from the delivery timestamp | `422` `return.window_closed` | «مهلت مرجوعی این سفارش تمام شده است.» | Rejected | `T-RET-002` | Covered |
| Return of a perishable/food item without a defect | Unsellable refund | Non-returnable unless defective, wrong or damaged within 24 h with photos | `422` `return.not_returnable` | «این کالا به دلیل ماهیت غذایی قابل مرجوعی نیست، مگر معیوب باشد.» | Rejected with the defect path offered | `T-RET-003` | Covered |
| Return with a missing or damaged item | Refund for goods not received back | Inspection step must record received quantity and condition | `409` `return.inspection_mismatch` | «مقدار دریافتی با درخواست هم‌خوان نیست.» | Partial refund or rejection | `T-RET-004` | Partial |
| Return of an already refunded item | Double refund | Refund is idempotent per return line | `409` `return.already_refunded` | «این قلم قبلاً بازگشت داده شده است.» | None | `T-RET-005` | Covered |
| Refund more than paid | Negative balance | Refund is capped at the paid amount per line | `422` `refund.exceeds_paid` | — | Clamp and log | `T-RET-006` | Covered |
| Double click on refund | Two refunds | `Idempotency-Key` on refund (D-15) | `200` (same result) | — | Second call returns the first | `T-RET-007` | Covered (`ParallelPaymentTests.Concurrent_refunds_never_refund_more_than_was_paid`: ten tabs, three repetitions, refunded never exceeds paid) |
| Refund to an expired card or closed gateway account | Money lost | Fall back to wallet and notify | `200` + `refund.fallback_wallet` | «بازگشت به کارت ممکن نشد؛ مبلغ به کیف پول شما واریز شد.» | Wallet credit | `T-RET-008` | Open |
| Refund when points were already spent | Points debt | Earned points are clawed back; spent points restored proportionally | `200` | — | Loyalty ledger entries | `T-RET-009` | Open |
| Return of a single-use coupon order | Coupon restored or not | Coupon is not restored (single use); the discount is not re-credited | `200` | «کد تخفیف استفاده‌شده بازنمی‌گردد.» | None | `T-RET-010` | Open |
| Restock of a returned perishable | Unsellable goods back in stock | Restock only when the inspection marks the item sellable | `200` | — | Ledger entry only for sellable quantity | `T-RET-011` | Partial |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Return rate | returned lines ÷ delivered lines | returns queue (`/returns`) |
| Refund amount | sum of refunds per period | returns queue (`/returns`) |
| Return reason mix | count by reason code | returns queue (`/returns`) |
| Time to refund | median(refund − approval) | returns queue (`/returns`, SLA age column) |
