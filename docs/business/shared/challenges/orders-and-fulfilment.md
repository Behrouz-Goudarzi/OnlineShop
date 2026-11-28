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
| Cancel after payment, before shipping | Money taken for a cancelled order | Cancel is allowed from `Paid`/`Processing`; it schedules a full refund and releases stock | `200` | «سفارش لغو شد و مبلغ به کیف پول شما برگشت.» | Refund + stock release + reversing accounting entry | `T-ORD-001` | Partial (cancel transition and stock release exist; refund scheduling is open) |
| Cancel after partial shipment | Refund for shipped goods | Only unshipped lines are cancellable; shipped lines follow the return flow | `409` `order.cancel_partial_not_allowed` | «اقلام ارسال‌شده باید از مسیر مرجوعی برگردند.» | Partial refund for the unshipped part | `T-ORD-002` | Open |
| Cancel after shipping | Goods in transit, money refunded | Not allowed; the return flow applies | `409` `order.invalid_transition` | «سفارش ارسال شده است؛ از گزینهٔ مرجوعی استفاده کنید.» | None | `T-ORD-003` | Covered (`OrderStatusMachineTests.ShippedOrderCannotBeCanceledDirectly`) |
| Item out of stock after payment | Partial fulfilment | Customer chooses: ship the rest, wait, or refund the missing line | `200` + `order.partial_fulfilment` | «یک قلم ناموجود شد. انتخاب کنید: ارسال بقیه، انتظار یا بازگشت وجه.» | Line-level refund or backorder | `T-ORD-004` | Open |
| Courier failure, lost parcel, failed attempts, wrong address, COD refusal | Order never closes | Each attempt is recorded; after N attempts the order goes to `Returned` | `200` | «مرسوله به فروشگاه برگشت؛ وجه بازگردانده می‌شود.» | Refund or re-ship | `T-ORD-005` | Open |
| Two admins change the same order | Lost update | Optimistic concurrency with rowversion (D-14) | `409` `order.concurrency_conflict` | «این سفارش توسط کاربر دیگری تغییر کرد؛ صفحه را تازه کنید.» | Client reloads and re-applies | `T-ORD-006` | Open |
| Order stuck in a state past the SLA | Silent backlog | SLA per state; a background job raises an alert and adds the order to an admin queue | `200` | Admin: «این سفارش از SLA گذشته است.» | None (alert only) | `T-ORD-007` | Open |
| Illegal transition through the API | Data corruption | Single state-machine guard; illegal transitions rejected with a code | `409` `order.invalid_transition` | «تغییر وضعیت از X به Y مجاز نیست.» | None | `T-ORD-008` | Covered (`OrderStatusMachineTests.IllegalTransitionsAreRejectedWithTheStableCode`, `LegacyCancelledValueIsStoredAsCanceled`) |
| Order notes added by two admins | Lost note | Notes are append-only rows, never an update | `201` | — | None | `T-ORD-009` | Open |
| Timeline requested for a large order | Slow response | Timeline is paginated | `200` | — | None | `T-ORD-010` | Open |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Orders per day | count of orders created, by day | dashboard (`screen: —`) |
| Fulfilment lead time | median(shipped − paid) | dashboard (`screen: —`) |
| Cancellation rate | cancelled ÷ created | reports (`screen: —`) |
| SLA breaches | orders past the state SLA | dashboard (`screen: —`) |
| Return rate | returned lines ÷ shipped lines | reports (`screen: —`) |
