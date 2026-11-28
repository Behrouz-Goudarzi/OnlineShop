# Pricing and promotions — challenge scenarios

## Normal flow

1. Product price is read from the catalog snapshot (per kilogram or per package).
2. Automatic promotions apply (quantity tiers, product discount policies).
3. A coupon, if any, applies to the remaining amount.
4. Loyalty or wallet redemption applies next.
5. Shipping is added, then the tax breakdown is derived from the tax-inclusive price (D-04).
6. The order stores the exact breakdown; the invoice prints it.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Flash sale starts or ends while the customer is in checkout | Price flips mid-flow | Price is re-evaluated at quote; the order locks the confirmed total (D-11) | `200` + `pricing.price_changed` | «قیمت این کالا تغییر کرد: از ۱۲۰٬۰۰۰ به ۹۵٬۰۰۰ تومان.» | Customer confirms the new total before paying | `T-PRM-001` | Covered (`PricingCalculatorTests.PriceChangeProducesAWarningForTheCustomer`, `RepricingCanBeTurnedOffByConfiguration`) |
| Coupon expires, is disabled, or hits its limit between apply and pay | Discount honoured after it should be | Coupon is revalidated at payment start and counted only on success (D-10) | `422` `coupon.invalid` | «این کد تخفیف دیگر معتبر نیست؛ مبلغ به‌روز شد.» | Recompute the total and show the difference | `T-PRM-002` | Partial (domain rule covered by `CouponTests.ExpiredCouponIsRejectedWithAReason`, `GlobalLimitIsEnforced`, `CouponThatHasNotStartedIsRejected`; re-validation at order creation verified by probe `P-CPN-ORDER-01`/`P-CPN-LIMIT-01`, API-level test still pending) |
| Coupon + flash sale + loyalty on one line | Discount exceeds the line price | D-02: totals never go below zero; line never below its floor | `200` | «تخفیف‌ها اعمال شد؛ مبلغ قابل پرداخت صفر شد.» | Clamp at zero; record which discount was truncated | `T-PRM-003` | Covered (`PricingCalculatorTests.TotalNeverGoesBelowZero`, `MinimumLineTotalFloorsAnAggressiveDiscount`) |
| Discount larger than the line price | Negative line total | Same as above; the excess is not carried to other lines | `200` | — | Clamp per line | `T-PRM-004` | Covered (`PricingCalculatorTests.TotalNeverGoesBelowZero`, `RoundingRemainderNeverExceedsTheRequestedDiscount`) |
| Bundle item removed, returned or out of stock | Bundle discount applied to a broken bundle | Bundle discount requires all bundle items present; removing one reverts to the sum of parts | `200` + `pricing.bundle_broken` | «با حذف یک قلم، تخفیف پکیج حذف شد.» | Recompute without the bundle price | `T-PRM-005` | Partial (bundle price exists, no bundle discount) |
| Free-shipping threshold crossed or lost after a coupon | Customer charged shipping unexpectedly | Threshold is evaluated on the post-discount subtotal, and the change is announced | `200` + `pricing.shipping_changed` | «با اعمال کد تخفیف، مبلغ سبد زیر حد ارسال رایگان رفت.» | Show the threshold gap and what to add | `T-PRM-006` | Partial (threshold covered by `PricingCalculatorTests.FreeShippingThresholdRemovesTheFee`; the `pricing.shipping_changed` announcement is still open) |
| Coupon sharing abuse, bulk account creation for referrals, self-referral | Discount farming | One coupon per order; per-user limit; referral requires a paid order and rejects the same phone/device | `422` `coupon.usage_limit` | «سهمیهٔ شما برای این کد تمام شده است.» | Block the redemption, keep the order | `T-PRM-007` | Partial (`CouponTests.PerUserLimitIsEnforced`, `ZeroLimitsMeanUnlimited`; probe `P-CPN-LIMIT-01` shows the second order rejected with `coupon.usage_limit`; referral abuse still open) |
| Price drop after purchase | Customer demands a refund of the difference | Price-match is off by default and configurable | `409` `pricing.price_match_disabled` | «سیاست بازگشت اختلاف قیمت فعال نیست.» | None | `T-PRM-008` | Open |
| Two requests redeem the last coupon at the same time | Coupon used twice | Race-safe counter with a conditional update | `409` `coupon.usage_limit` | «سهمیهٔ این کد تمام شد.» | One request wins, the other recomputes without the coupon | `T-PRM-009` | Partial (`CouponRedemptionService.ConsumeAsync` uses a conditional `ExecuteUpdateAsync` on `UsedCount < GlobalLimit`; the parallel-request test is pending as `P-CPN-RACE-01`) |
| Zero-price or 100% discount order | Free order bypassing payment | A zero total order moves straight to `Paid` with a zero-value payment record | `201` | «سفارش شما ثبت شد.» | No gateway call; accounting posts a zero-value entry | `T-PRM-010` | Open |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Discount rate | total discount ÷ gross merchandise value | dashboard (`screen: —`) |
| Coupon redemption rate | successful redemptions ÷ issued codes | reports (`screen: —`) |
| Average discount per order | total discount ÷ paid orders | reports (`screen: —`) |
| Promotion lift | revenue during promotion ÷ revenue in the same window before | reports (`screen: —`) |
