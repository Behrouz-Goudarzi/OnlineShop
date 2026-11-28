# Decision register

Every open product decision is resolved here with a default so implementation never blocks.
Each row records the reason and the configuration key that changes it later without a code
change. A decision that is not yet wired to configuration says so explicitly in **Config**.

| ID | Topic | Default | Reason | Config key | Impact |
| --- | --- | --- | --- | --- | --- |
| D-01 | Money representation | Integer minor units (Rial) plus currency code. UI shows Toman. Half-up rounding per line. Order-level discounts spread across lines in proportion; the remainder goes to the last line. | Integer arithmetic removes floating-point drift; Iranian retail quotes in Toman while the ledger stores Rial. | `Currency:Code`, `Currency:DisplayUnit` | Money value objects, cart quote, invoice, accounting postings |
| D-02 | Price calculation order | Base/sale price → automatic promotions → coupon → loyalty/wallet redemption → shipping → tax. Totals never go below zero. A line never goes below its configured minimum or cost floor. | One order of operations means the cart, the order and the invoice always agree. | `Pricing:CalculationOrder` (fixed list, editable) | Pricing engine, cart quote, order snapshot |
| D-03 | Discount stacking | One coupon per order. Automatic promotions stack unless marked `Exclusive`. Conflicting exclusives: the cheapest-for-customer wins. Gift cards and wallet are payment methods, never discounts. | Prevents coupon stacking abuse while keeping ordinary promotions combinable. | `Pricing:AllowMultipleCoupons` (default false) | Pricing engine, coupon module |
| D-04 | Tax | Displayed prices are tax-inclusive. VAT rate is per category. Breakdown is computed per line and printed on the invoice. | Iranian retail shows final prices; per-line breakdown is what the tax authority expects on an invoice. | `Tax:DefaultRate`, `Tax:CategoryOverrides` | Pricing engine, invoice, accounting |
| D-05 | Stock reservation | Reserve at checkout start for 15 minutes; extend to 20 after a payment redirect. Release on expiry, cancel or payment failure. | Long enough to finish a gateway round trip, short enough to free abandoned stock. | `Inventory:ReservationMinutes`, `Inventory:PaymentRedirectExtensionMinutes` | Inventory reservations, checkout, background release job |
| D-06 | Returns | 7 days from delivery. Perishable, food, hygiene and personalised goods are not returnable unless defective, wrong or damaged, reported within 24 h with photo evidence. Refund to wallet by default; gateway refund on request after inspection. | Food retail cannot accept arbitrary returns, but must honour its own mistakes. | `Returns:WindowDays`, `Returns:DefectReportHours`, `Returns:DefaultRefundTarget` | Returns/RMA module, storefront return request |
| D-07 | Refund amount | Proportional to what was actually paid per line (after discounts). Shipping refunded only when the shop is at fault. Points earned on returned lines are clawed back; points spent are restored proportionally. | Refunding the list price would over-refund discounted orders. | `Returns:RefundShippingOnShopFault` | Returns, wallet, loyalty |
| D-08 | Late payment | If a gateway confirms after the reservation expired: accept and fulfil when stock still exists; otherwise auto-refund within the configured window and notify the customer. | Never lose a real payment, never oversell. | `Payments:LatePaymentRefundHours` | Payments, inventory, notifications |
| D-09 | Cash on delivery | Allowed up to a configurable amount, in enabled cities, for customers with no failed-COD history. Phone verification required. | COD fraud is the main loss channel in Iranian e-commerce. | `Payments:CodMaxAmount`, `Payments:CodCities`, `Payments:CodRequirePhoneVerification` | Payments, checkout, customer profile |
| D-10 | Coupon usage counting | Counted when payment succeeds; released on cancel or failed payment. Per-user and global limits enforced race-safely. | Counting on apply would burn codes on abandoned carts. | `Coupons:ReservationMinutes` | Coupons, payments callback |
| D-11 | Price change after add-to-cart | Re-price at checkout, show a "price changed" notice with old and new values, never charge more than the confirmed total. Price is locked when the order is created. | The customer must consent to the final number. | `Pricing:RepriceOnCheckout` (default true) | Cart, checkout, order snapshot |
| D-12 | Guest cart merge | Merge by SKU on login: take the higher quantity, capped by stock and the per-order limit, and tell the customer what changed. | Avoids silent loss of either cart. | `Cart:MergeStrategy` (default `HigherQuantity`) | Cart, auth |
| D-13 | Time | Store UTC; display Asia/Tehran and Jalali. Schedules (flash sales, delivery slots) are defined in Tehran time. | Single storage zone, correct local presentation. | `Time:DisplayTimeZone` (default `Asia/Tehran`) | Every date in API and UI |
| D-14 | Concurrency | Optimistic concurrency (rowversion / ETag, `If-Match`) on orders, products, prices and stock. Conflict returns 409 with a readable message. | Two admins editing the same row must not silently overwrite each other. | n/a (schema level) | Products, orders, stock |
| D-15 | Idempotency | `Idempotency-Key` required on POST for order creation, payment, refund, return and wallet changes. Keys kept 24 h; a repeat returns the original result. | Retries and double clicks must not duplicate money movement. | `Idempotency:RetentionHours` (default 24) | Orders, payments, returns, wallet |
| D-16 | Honest persuasion | No fake scarcity, fake countdowns, fake social proof or pre-ticked upsells. Urgency only from real data. | Trust is the conversion asset for a grocery shop. | n/a (product rule) | Storefront copy and badges |
| D-17 | Oversell | Never oversell. Conditional atomic decrement; on failure return a clear out-of-stock response. Per-order quantity limit configurable. | The single most damaging failure in grocery retail. | `Inventory:MaxQuantityPerOrder` | Inventory, cart, checkout |
| D-18 | Accounting | Postings are immutable; corrections use reversing entries; posting into a closed period is rejected. | Auditability of the ledger. | `Accounting:ClosedPeriods` | Accounting, invoice |
| D-19 | Personal data | Mask phone, national ID and address in admin lists; reveal on demand with an audit entry. Never log PII or payment data. Support export and anonymisation. | Legal minimum for Iranian retail plus GDPR-shaped export. | `Privacy:MaskInLists` (default true) | Admin lists, audit log, privacy endpoints |
| D-20 | Notifications | Queued with retries; SMS failure falls back to email or in-app. Notification failure never blocks an order. | A dead SMS gateway must not stop sales. | `Notifications:ChannelPriority` | Notifications, orders |

## Round 3 decisions (D-21 and later)

| ID | Topic | Default | Reason | Config key | Impact |
| --- | --- | --- | --- | --- | --- |
| D-21 | Idempotency conflict | A repeated `Idempotency-Key` with the **same** body returns the original result. A repeated key with a **different** body must return `409 idempotency.key_reused`. | Returning the first result for a different body would silently accept a request the caller did not make. **Not implemented yet**: a probe found that the current handler returns the original order for any body. Tracked as `P-IDEM-CONFLICT-01` for the test stage. | none (behaviour, not a knob) | Needs a stored request fingerprint on `Order` plus a migration; no config surface. |
| D-22 | Coupon rejection status | A rejected coupon returns `422` with `coupon.invalid` or `coupon.usage_limit`. `429` stays reserved for rate limiting. | The earlier scenario table said `429`; that is the wrong signal for a business rule. The storefront shows the reason next to the field either way. | none | `docs/business/shared/challenges/pricing-and-promotions.md` corrected. |
| D-23 | Coupon usage counting | A redemption is `Reserved` when the order is written, `Consumed` when payment succeeds, `Released` on cancel, expiry or payment failure. `UsedCount` only moves on `Consumed`. | Matches D-10 and keeps a failed payment from burning a customer's quota. | none | `CouponRedemption` status column; `GET /api/admin/coupons/{id}/performance` reports reserved, consumed and released separately. |
| D-24 | Stock-take below reserved | A manual adjustment that pushes on-hand below the active reserved quantity is **applied** and returns a warning that lists the affected reservations. | Round 3 §4 asks for a warning plus the list; rejecting the correction would leave the ledger disagreeing with the shelf the warehouse just counted. The admin then releases or re-plans the listed holds. | `Inventory:LowStockThreshold` (alert level, default 5); the warning itself has no knob | `POST /api/inventory/adjustments` returns `{ warning, affectedReservations }`; `docs/business/shared/challenges/inventory-and-cart.md` corrected from "reject" to "warn". |
| D-24b | Back-in-stock batching | One restock notifies at most `Inventory:BackInStockBatchSize` waiting customers per dispatcher tick; the rest stay queued on the same message. | A popular product can have thousands of waiters, and one burst would flood the mail provider. | `Inventory:BackInStockBatchSize` (default 50), `Inventory:LowStockAlertRecipient` (empty keeps alerts in the outbox) | `InventoryOutboxDispatcher`; the queue and outbox are visible in the back office under «در انتظار موجودی». |
| D-25 | Payment verification | A pending payment waits `Payments:VerifyAfterMinutes` for a callback, then the provider is asked directly; after `Payments:AbandonAfterMinutes` an unconfirmed payment is marked failed. | A missing callback must not leave a paid order stuck, and an abandoned attempt must not block the reservation forever. | `Payments:VerifyAfterMinutes` (15), `Payments:AbandonAfterMinutes` (120) | `PaymentVerificationWorker` plus `POST /api/payments/verify-pending` for support. |
| D-25b | Double payment | A second successful payment for an order that is already paid is accepted and refunded to the wallet automatically, keyed `overpay:<token>`. | The customer's money must come back without an admin noticing it by hand, and the key makes a retried callback harmless. | none (behaviour) | `ConfirmPaymentEndpoint` and the verify worker both take this path; the callback audit records `overpaid:refunded`. |
| D-25c | Cash-on-delivery ceiling | COD is offered only when the order total is at or below `Payments:CodMaxAmount`, **expressed in the display currency the customer sees** (Toman by default), and only in `Payments:CodCities` when that list is non-empty. | D-09 needs a hard ceiling; quoting it in the same unit as the order total avoids a silent 10× error. | `Payments:CodMaxAmount` (500,000 Toman), `Payments:CodCities` (empty = all cities) | `ICashOnDeliveryPolicy` is asked by `CreateOrderHandler`; a rejected COD order returns 422 `payment.cod_limit` or `payment.cod_city`. |
| D-26 | Partial shipment status | A partly shipped order carries its own status `PartiallyShipped` (11) and a failed delivery carries `DeliveryFailed` (12), so the queue, the customer tracking page and the timeline all read the truth from one field. The status follows the lines: everything shipped is `Shipped`, everything shipped or cancelled is `Shipped` (or `Canceled` when nothing shipped). | A boolean flag next to an unchanged status would let the list, the badge and the timeline disagree, and the warehouse queue could not filter on it. | none (behaviour) | `OrderStatusMachine` plus the `FulfilmentTests` suite; the back-office status filter and `lib/orderStatus.ts` mirror the table. |
| D-26b | Fulfilment SLA | An order that sits in `Paid`, `Processing`, `PartiallyShipped` or `DeliveryFailed` longer than `Orders:FulfilmentSlaHours` appears in `GET /api/orders/sla` and in the back-office banner. The clock restarts on every status change, so a re-ship after a failed delivery is not counted as overdue from the original payment. | A silent backlog is the most common warehouse failure, and the age has to be measurable from one stored timestamp. | `Orders:FulfilmentSlaHours` (48), `Orders:SlaQueuePageSize` (100) | `FulfilmentSlaEndpoint` and the `slaBanner` on the orders page. |

## How to change a decision

1. Change the value under the **Config key** in `appsettings.json` (or the SiteSettings admin screen when the key is listed there).
2. If the decision changes behaviour that is asserted in a test, update the test in the same commit and add a ledger entry with the decision ID.
3. Never change a decision silently: the ledger entry is the record of why the default moved.

## Decisions that are still not wired to configuration

| ID | Missing wiring | Follow-up |
| --- | --- | --- |
| D-01 | Rounding is fixed to half-up in `PricingCalculator` (`Pricing:DefaultTaxRate` etc. are configurable) | expose the rounding mode in SiteSettings if the ledger ever needs banker's rounding |
| D-02 | Calculation order is fixed in code; `Pricing:MinimumLineTotal`, `Pricing:FreeShippingThreshold` and `Pricing:MaxQuantityPerOrder` are wired | expose the promotion ordering list |
| D-03 | `AllowMultipleCoupons` does not exist yet (no coupon module) | add with the coupon slice |
| D-06, D-07 | No returns module yet | add with the returns slice |
| D-09 | COD rules are not enforced anywhere | add with the payment slice |
| D-10 | No coupon module yet | add with the coupon slice |
| D-12 | Cart merge is not implemented | add with the cart slice |
| D-15 | Only order creation is idempotent today | generalise in the foundation slice |
| D-18 | No closed-period concept | add with the accounting slice |
| D-19 | Masking is not applied in admin lists | add with the privacy slice |
| D-20 | No notification queue | add with the notification slice |

## Wired in the pricing slice (2026-11-28)

| ID | Config key | Where it is read |
| --- | --- | --- |
| D-01 | `Currency:DisplayUnit`, whole-Rial rounding in `PricingCalculator` | `Services/Pricing/Pricing/Domain/Pricing/PricingCalculator.cs` |
| D-02 | `Pricing:FreeShippingThreshold`, `Pricing:MinimumLineTotal`, `Pricing:MaxQuantityPerOrder` | `Services/Pricing/Pricing/Domain/Pricing/PricingOptions.cs` |
| D-04 | `Pricing:DefaultTaxRate`, `Pricing:PricesIncludeTax` | same options class; per-category rate is read from `PricingLineInput.CategoryTaxRate` when supplied |
| D-11 | `Pricing:RepriceOnCheckout` | same options class; `POST /api/cart/quote` returns the warning list |
