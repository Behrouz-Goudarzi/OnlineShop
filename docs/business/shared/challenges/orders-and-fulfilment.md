# Orders and fulfilment — challenge scenarios

## Normal flow

1. Order is created in `PendingPayment` with a price snapshot and reserved stock.
2. Payment success moves it to `Paid`.
3. Warehouse picks and packs; the order moves to `Processing`, then `Shipped` with a tracking number.
4. Delivery moves it to `Delivered`.
5. A return request can move it to `Returned`; a refund moves it to `Refunded`.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Cancel after payment, before shipping | Money taken for a cancelled order | Cancel is allowed from `Paid`/`Processing`; it releases the reservation, releases the coupon, restocks the unshipped goods and reports the money to refund | `200` | «سفارش لغو شد و مبلغ به کیف پول شما برگشت.» | Refund through `POST /api/payments/refunds` + stock release + reversing accounting entry | `T-FUL-005` | Partial (transition, stock release and restock exist; the refund call is the operator's step) |
| Cancel after partial shipment | Refund for shipped goods | Only unshipped lines are cancellable; shipped lines follow the return flow | `409` `order.cancel_partial_not_allowed` | «اقلام ارسال‌شده باید از مسیر مرجوعی برگردند.» | Partial refund for the unshipped part | `T-FUL-006` | Covered (`FulfilmentTests.Goods_that_already_shipped_cannot_be_cancelled`) |
| Cancel after shipping | Goods in transit, money refunded | Not allowed; the return flow applies | `409` `order.invalid_transition` | «سفارش ارسال شده است؛ از گزینهٔ مرجوعی استفاده کنید.» | None | `T-ORD-003` | Covered (`OrderStatusMachineTests.ShippedOrderCannotBeCanceledDirectly`) |
| Item out of stock after payment | Partial fulfilment | The order becomes `PartiallyShipped`; the admin ships the rest or cancels the missing quantity, which restocks it and reports the money to refund | `200` `PartiallyShipped` / `200` + `canceledAmount` | «لغو ثبت شد. … آمادهٔ بازگشت به مشتری است.» | Line-level refund through `POST /api/payments/refunds` | `T-FUL-001`, `T-FUL-004`, `T-FUL-005` | Covered (domain) / Partial (endpoint probe `P-FUL-03`) |
| Courier failure, lost parcel, failed attempts, wrong address, COD refusal | Order never closes | The attempt is recorded with its reason and the order moves to `DeliveryFailed`; from there it is re-shipped or closed with a refund | `200` `DeliveryFailed` | «تحویل ناموفق ثبت شد.» | Re-ship (`Shipped`) or refund | `T-FUL-007` | Covered (domain) / Partial (endpoint probe `P-FUL-07`) |
| Two admins change the same order | Lost update | Optimistic concurrency with rowversion (D-14) | `409` `order.concurrency_conflict` | «این سفارش توسط کاربر دیگری تغییر کرد؛ صفحه را تازه کنید.» | Client reloads and re-applies | `T-ORD-006` | Open |
| Order stuck in a state past the SLA | Silent backlog | `GET /api/orders/sla` lists orders past `Orders:FulfilmentSlaHours` (48 h), measured from the last status change; the back office shows the count and a filter | `200` | Admin: «N سفارش بیش از 48 ساعت در صف انجام مانده است.» | None (alert only) | `P-FUL-17` | Partial (endpoint probe; no automated test yet) |
| Illegal transition through the API | Data corruption | Single state-machine guard; illegal transitions rejected with a code | `409` `order.invalid_transition` | «تغییر وضعیت از X به Y مجاز نیست.» | None | `T-ORD-008` | Covered (`OrderStatusMachineTests.IllegalTransitionsAreRejectedWithTheStableCode`, `LegacyCancelledValueIsStoredAsCanceled`) |
| Order notes added by two admins | Lost note | Notes are append-only rows, never an update, and each one also appears in the timeline | `200` | — | None | `T-FUL-008` | Covered (`FulfilmentTests.A_note_is_kept_and_shown_in_the_timeline`, `An_empty_note_is_rejected`) |
| Timeline requested for a large order | Slow response | The timeline is one indexed read per order (`IX_OrderTimeline_OrderId_OccurredAt`) and is capped by the order's own history; a very long history is the next pagination step | `200` | — | None | `T-FUL-009` | Partial (indexed read and actor recorded; pagination open) |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Orders per day | count of orders created, by day | dashboard (`screen: —`) |
| Fulfilment lead time | median(shipped − paid) | dashboard (`screen: —`) |
| Cancellation rate | cancelled ÷ created | reports (`screen: —`) |
| SLA breaches | orders past the state SLA | dashboard (`screen: —`) |
| Return rate | returned lines ÷ shipped lines | reports (`screen: —`) |
