# Inventory and cart — challenge scenarios

## Normal flow

1. Customer opens a product; the storefront reads `GET /api/catalog/products/{id}` and
   `GET /api/inventory/availability`.
2. `POST /api/cart/items` stores the line with the product snapshot (price, unit, min/max/increment).
3. At checkout start the order reserves stock for 15 minutes (D-05).
4. Payment redirect extends the reservation to 20 minutes.
5. On payment success the reservation is consumed and a ledger entry is written.
6. On expiry, cancel or payment failure the reservation is released and the ledger records the release.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Two customers buy the last unit at the same moment | Oversell | D-17: the reservation check and insert run in one serializable transaction, so the loser never sees a negative balance | `409` `inventory.insufficient_stock` | «این کالا همین حالا تمام شد. موجودی به‌روز شد.» | Loser's cart keeps the line with quantity clamped to available | `T-INV-001` | Covered (`ParallelInventoryTests.The_last_unit_is_sold_to_exactly_one_buyer` and `Stock_that_is_already_reserved_cannot_be_sold_again`) |
| Admin changes stock while items are reserved | Reserved quantity silently eaten | D-24: the adjustment applies and returns a warning listing the affected reservations | `200` + `{ warning, affectedReservations }` | «موجودی انبار کمتر از مقدار رزروشده است؛ سفارش‌های فهرست‌شده ممکن است کسر موجودی بخورند.» | Admin releases or re-plans the listed holds | `T-INV-002` | Covered (`P-INV-28`, `P-INV-31`, `P-INV-32`) |
| Product unpublished/deleted/variant removed while in cart | Customer pays for something unbuyable | Cart line is revalidated at quote and at order creation | `422` `cart.product_unavailable` | «این کالا دیگر قابل خرید نیست و از سبد حذف شد.» | Remove or flag the line; show what changed | `T-CRT-001` | Open |
| Reservation expires during the payment redirect | Paid order with no stock | D-08: accept and fulfil if stock exists, otherwise auto-refund | `200` + `payment.late_accepted` or `202` + `payment.refund_scheduled` | «پرداخت شما ثبت شد؛ سفارش در حال بررسی موجودی است.» | Refund job within `Payments:LatePaymentRefundHours` | `T-INV-003` | Open |
| Quantity is zero, negative, decimal, huge, or above the limit | Corrupt line or denial of service | Quantity must respect min/max/increment and `Inventory:MaxQuantityPerOrder` | `400` `cart.quantity_invalid` | «تعداد وارد‌شده مجاز نیست. حداقل ۱۰۰ گرم و پلهٔ ۱۰۰ گرمی است.» | None needed; request rejected before persistence | `T-CRT-002` | Covered (min/max/increment) |
| Client sends a tampered price or SKU | Price manipulation | The client never sends prices; the server reads the catalog snapshot (D-02) | `400` `request.unknown_field` | «درخواست نامعتبر است.» | Reject unknown fields | `T-CRT-003` | Covered (`IdorAndMassAssignmentTests.A_client_cannot_send_a_price_and_have_it_used` and `PricingQuoteTests.The_quote_uses_the_catalog_price_and_not_the_one_in_the_body`) |
| Stock-take adjustment makes on-hand lower than reserved | Negative available stock | D-24: apply, warn, list the holds | `200` + warning | «موجودی انبار کمتر از مقدار رزروشده است.» | Admin releases the listed reservations | `T-INV-004` | Covered (`P-INV-28`) |
| Warehouse transfer partly received or cancelled halfway | Stock counted twice or lost | Transfer has a per-line received quantity; the remainder returns to the source on cancel; a partly received transfer may still be cancelled | `200` `inventory.transfer_partial` | «بخشی از انتقال ثبت شد؛ باقی‌مانده به مبدأ برگشت.» | Two ledger entries: TransferOut (full) and TransferIn (received); cancel books TransferIn for the outstanding | `T-INV-005` | Covered (`InventoryTests`, `P-INV-08`…`P-INV-17`) |
| Back-in-stock flood: many users wait for one unit | Everyone notified for one item | One waiting row per (product, email); one batched job per product with `Inventory:BackInStockBatchSize` per tick (D-24b) | `200` | «ثبت شد. به‌محض موجود شدن این کالا به شما ایمیل می‌زنیم.» | Remaining subscribers stay queued on the same outbox message | `T-INV-006` | Covered (`InventoryTests`, `P-INV-18`…`P-INV-26`) |
| Physical stock count differs from the ledger | Correction hides the previous balance | Record system quantity, physical quantity and the difference; append the difference to the stock ledger atomically | `201` | شمارش و مغایرت ثبت شد | Stocktake remains as the audit record | `T-INV-007` | Covered (`ParallelInventoryTests.A_stocktake_records_the_system_count_and_posts_its_difference`) |
| Cart holds an archived product at checkout | Order created for an archived item | Quote and order creation reject non-published products | `422` `cart.product_unavailable` | «این کالا از فروش خارج شده است.» | Line removed from the quote | `T-CRT-004` | Covered (`PricingQuoteTests.An_order_for_an_unpublished_product_is_refused`) |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Stock-out rate | requests for an out-of-stock product ÷ total product views | dashboard (`screen: —`) |
| Reservation expiry rate | expired reservations ÷ created reservations, per day | inventory (`screen: —`) |
| Oversell incidents | count of negative available balances detected | inventory (`screen: —`) |
| Cart abandonment | carts with items and no order after 24 h ÷ carts with items | dashboard (`screen: —`) |
| Waiting customers per product | pending `BackInStockSubscription` rows grouped by product | inventory → «در انتظار موجودی» |
| Failed notifications | outbox rows with `LastError` and `ProcessedAt` null | inventory → «در انتظار موجودی» |
