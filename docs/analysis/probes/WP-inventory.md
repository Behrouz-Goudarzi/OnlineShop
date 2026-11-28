# WP8 — Inventory probes (2026-11-28)

Environment: `ASPNETCORE_ENVIRONMENT=Development`, `ASPNETCORE_URLS=http://localhost:5199`,
`Database:MigrateOnStartup=true`, `Seed:CreateDemoUsers=true`, one LocalDB database shared by every
module (`OnlineShop_Probe`). Demo users use `Aa@123456`.

Tokens: `POST /api/auth/login/backoffice` (staff), `POST /api/auth/login` (customer).
Fixtures: product `8fd428d1-1e81-49a1-992d-ddbe8a2c61f8`, source location
`265e9346-1d0b-4eba-ba51-bb2aa0156570`, destination location `8a3ee59a-38fd-4888-8281-96b956582031`
(created by the probe), zone `9a3e7733-c9d2-410f-8b29-530e29bef5af`, method
`408aadaf-33cc-4e70-9846-11caf8875c2a`.

Every probe below becomes a pending test ID for §13.

## Transfers

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-01 | `GET /api/inventory/transfers` anonymous | 401 | 401 | Pass |
| P-INV-02 | Same as customer | 403 | 403 | Pass |
| P-INV-03 | Same as warehouse | 200 `[]` | 200 `[]` | Pass |
| P-INV-04 | `POST /api/inventory/transfers` same source and destination | 400 | 400 «مبدأ و مقصد انتقال باید متفاوت باشند.» | Pass |
| P-INV-05 | `POST` with `lines: []` | 400 | 400 «انتقال باید حداقل یک قلم داشته باشد.» | Pass |
| P-INV-06 | `POST` with an unknown location | 400 | 400 «محل نگهداری مبدأ یا مقصد پیدا نشد.» | Pass |
| P-INV-07 | `POST` with `quantity: -5` | 400 | 400 «A transfer line must move a positive quantity.» | Pass |
| P-INV-08 | `POST` valid transfer (100 units) | 201 `Requested` | 201 `Requested` | Pass |
| P-INV-09 | `GET /api/inventory/transfers/{id}` | 200 | 200 `Requested` | Pass |
| P-INV-10 | `POST .../{id}/ship` | 200 `InTransit` | 200 `InTransit`, `shippedAt` set | Pass |
| P-INV-11 | `POST .../{id}/ship` again | 409 | 409 «cannot move from InTransit to InTransit» | Pass |
| P-INV-12 | `POST .../{id}/receive` 40 of 100 | 200 `PartiallyReceived` | 200 `PartiallyReceived` | Pass |
| P-INV-13 | `POST .../{id}/receive` 100 with 60 outstanding | 409 | 409 «Cannot receive 100 when only 60.0000 is outstanding.» | Pass |
| P-INV-14 | `POST .../{id}/receive` remaining 60 | 200 `Received` | 200 `Received`, `completedAt` set | Pass |
| P-INV-15 | `POST .../{id}/cancel` on a received transfer | 409 | 409 «Only a transfer that has not fully arrived can be cancelled.» | Pass |
| P-INV-16 | Cancel a second transfer after a partial receipt | 200 `Cancelled` | 200 `Cancelled` | Pass |
| P-INV-17 | `GET /api/inventory/transfers?status=Cancelled` | 200, the cancelled row | 200 with the row | Pass |

Ledger check after P-INV-08…P-INV-16: source `11500 → 11390` (−100 shipped, −30 shipped, +20 returned
by the cancel), destination `0 → 110` (100 + 10 received). The append-only ledger matches the
transfers exactly.

## Back-in-stock and outbox

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-18 | `POST /api/products/{id}/back-in-stock` anonymous, valid email | 200 `alreadyWaiting:false` | 200 `{"subscribed":true,"alreadyWaiting":false}` | Pass |
| P-INV-19 | Same email again | 200 `alreadyWaiting:true` | 200 `{"subscribed":true,"alreadyWaiting":true}` | Pass |
| P-INV-20 | `POST` with `email: "nope"` | 400 | 400 «ایمیل معتبر وارد کنید.» | Pass |
| P-INV-21 | `GET /api/inventory/back-in-stock` anonymous | 401 | 401 | Pass |
| P-INV-22 | Same as customer | 403 | 403 | Pass |
| P-INV-23 | Same as warehouse | 200 with `waiting: 1` | 200 `[{"productId":…,"waiting":1,…}]` | Pass |
| P-INV-24 | `GET /api/inventory/outbox` before notify | 200 `[]` | 200 `[]` | Pass |
| P-INV-25 | `POST /api/inventory/back-in-stock/{id}/notify` | 200 `queued` | 200 `{"queued":true}` | Pass |
| P-INV-26 | `GET /api/inventory/outbox` after notify | 200 with one `BackInStock` row | 200, `type: BackInStock`, `attempts: 0` | Pass |

## Reservations, stock-take and adjustments

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-27 | `POST /api/orders` reserving 3000 with only 2500 on hand | 409 | 409 «موجودی کافی برای تکمیل این سفارش وجود ندارد.» | Pass |
| P-INV-27b | `POST /api/orders` reserving 400 with 500 on hand | 201 `PendingPayment` | 201, total 362000 | Pass |
| P-INV-29 | `POST /api/inventory/adjustments` `-99999` | 400 | 400 «موجودی این محل کمتر از مقدار کاهش درخواستی است.» | Pass |
| P-INV-30 | `POST /api/inventory/adjustments` with an empty reason | 400 | 400 «دلیل اصلاح موجودی الزامی است.» | Pass |
| P-INV-31 | `GET /api/inventory/availability?productIds=…` with a live hold | 200 `reserved: 400` | 200 `onHand 500, reserved 400, available 100` | Pass |
| P-INV-28 | `POST /api/inventory/adjustments` `-200` so on-hand (300) falls under reserved (400) | 200 with a warning and the affected reservation | 200 `{"warning":"موجودی انبار کمتر از مقدار رزروشده است…","affectedReservations":[{"orderId":"ee78ad1e…","quantity":400,…}]}` | Pass |
| P-INV-32 | `GET /api/inventory/availability` after the adjustment | 200 `available: -100` | 200 `onHand 300, reserved 400, available -100` | Pass |

## Notes

- The stock-take probe shows the documented behaviour of Round 3 §4: the correction applies (the shelf
  is the truth) and the admin gets a warning plus the list of reservations now at risk. This differs
  from the earlier `inventory-and-cart` table, which proposed rejecting the adjustment; the challenge
  doc has been updated to match, and the rule is recorded as decision D-24.
- `IReadDbContext.Query<T>()` is `AsNoTracking()`. Every handler that intends to save reads through
  `db.Set<T>()`; the availability and outbox reads above are read-only and use `Query<T>()` on purpose.
