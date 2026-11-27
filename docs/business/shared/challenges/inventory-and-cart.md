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
| Two customers buy the last unit at the same moment | Oversell | D-17: conditional atomic decrement; the loser gets a conflict, never a negative balance | `409` `inventory.insufficient_stock` | «این کالا همین حالا تمام شد. موجودی به‌روز شد.» | Loser's cart keeps the line with quantity clamped to available | `T-INV-001` | Open |
| Admin changes stock while items are reserved | Reserved quantity silently eaten | Available = on-hand − reserved; admin adjustment cannot push available below zero without an explicit override | `409` `inventory.reserved_conflict` | «تعداد رزروشده بیشتر از موجودی جدید است. ابتدا رزروها را آزاد کنید.» | Reject the adjustment; show reserved vs on-hand | `T-INV-002` | Partial |
| Product unpublished/deleted/variant removed while in cart | Customer pays for something unbuyable | Cart line is revalidated at quote and at order creation | `422` `cart.product_unavailable` | «این کالا دیگر قابل خرید نیست و از سبد حذف شد.» | Remove or flag the line; show what changed | `T-CRT-001` | Open |
| Reservation expires during the payment redirect | Paid order with no stock | D-08: accept and fulfil if stock exists, otherwise auto-refund | `200` + `payment.late_accepted` or `202` + `payment.refund_scheduled` | «پرداخت شما ثبت شد؛ سفارش در حال بررسی موجودی است.» | Refund job within `Payments:LatePaymentRefundHours` | `T-INV-003` | Open |
| Quantity is zero, negative, decimal, huge, or above the limit | Corrupt line or denial of service | Quantity must respect min/max/increment and `Inventory:MaxQuantityPerOrder` | `400` `cart.quantity_invalid` | «تعداد وارد‌شده مجاز نیست. حداقل ۱۰۰ گرم و پلهٔ ۱۰۰ گرمی است.» | None needed; request rejected before persistence | `T-CRT-002` | Covered (min/max/increment) |
| Client sends a tampered price or SKU | Price manipulation | The client never sends prices; the server reads the catalog snapshot (D-02) | `400` `request.unknown_field` | «درخواست نامعتبر است.» | Reject unknown fields | `T-CRT-003` | Open |
| Stock-take adjustment makes on-hand lower than reserved | Negative available stock | Adjustment is rejected while reservations exceed the new on-hand | `409` `inventory.reserved_conflict` | «موجودی جدید کمتر از مقدار رزروشده است.» | Reject; suggest releasing reservations first | `T-INV-004` | Open |
| Warehouse transfer partly received or cancelled halfway | Stock counted twice or lost | Transfer has a per-line received quantity; the remainder returns to the source | `200` `inventory.transfer_partial` | «بخشی از انتقال ثبت شد؛ باقی‌مانده به مبدأ برگشت.» | Two ledger entries: TransferOut (full) and TransferIn (received) | `T-INV-005` | Open |
| Back-in-stock flood: many users wait for one unit | Everyone notified for one item | Notification is sent to the first N subscribers where N = quantity received, then the list closes | `200` | «به شما اطلاع دادیم؛ موجودی محدود است.» | Remaining subscribers stay queued | `T-INV-006` | Open |
| Cart holds an archived product at checkout | Order created for an archived item | Quote and order creation reject non-published products | `422` `cart.product_unavailable` | «این کالا از فروش خارج شده است.» | Line removed from the quote | `T-CRT-004` | Open |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Stock-out rate | requests for an out-of-stock product ÷ total product views | dashboard (`screen: —`) |
| Reservation expiry rate | expired reservations ÷ created reservations, per day | inventory (`screen: —`) |
| Oversell incidents | count of negative available balances detected | inventory (`screen: —`) |
| Cart abandonment | carts with items and no order after 24 h ÷ carts with items | dashboard (`screen: —`) |
