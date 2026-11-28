# WP10 — Fulfilment probes (2026-11-28)

Environment: Development, `http://localhost:5199`, LocalDB `OnlineShop_Probe`, demo users with
`Aa@123456` (`admin@`, `warehouse@`, `customer@`). Products used: آلو بخارا
`e7ec8b1f-1495-47f4-8b06-7823423aa33c` (100 g steps) and انجیر خشک
`d64febcf-c941-4067-a47e-91c2941124f7`. Orders `38ecf193-6a16-45c3-be01-5ab1a33c88ed` and its
successor were created through `POST /api/orders` and moved to `Paid` with `PUT /api/orders/{id}/status`
`{"status":7}`.

## Partial shipment, partial cancel, notes and timeline

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-FUL-01 | `POST /api/orders/{id}/ship` with one line of 200 of 200 | 200, status `PartiallyShipped`, outstanding 300 | 200, `PartiallyShipped`, `partiallyShipped:true`, outstanding 300 | Pass |
| P-FUL-02 | Ship 999 of a 300-unit line | 409 `order.shipment_quantity_invalid` | 409 «برای «آلو بخارا» فقط 300.0000 واحد باقی مانده است.» | Pass |
| P-FUL-03 | `POST /api/orders/{id}/cancel-lines` 100 of 300 | 200, `canceledAmount` 34,000, one restock row | 200, `PartiallyShipped`, 34,000, `restockedLines:1` | Pass |
| P-FUL-04 | `POST /api/orders/{id}/notes` | 200 with the note and its author | 200, author = the admin user id | Pass |
| P-FUL-05 | `GET /api/orders/{id}/timeline` | every step in order | 8 entries: Created, PendingPayment, Paid, LineShipped, Processing, PartiallyShipped, LineCanceled, Note | Pass |
| P-FUL-06 | Ship the remaining outstanding quantity | 200, `Shipped`, outstanding 0 | 200, `Shipped`, `partiallyShipped:false` | Pass |
| P-FUL-07 | `POST /api/orders/{id}/delivery-failed` `CourierFailure` | 200, `DeliveryFailed` | 200, `DeliveryFailed`, reason recorded | Pass |
| P-FUL-08 | `PUT /api/orders/{id}/status` `{"status":4}` after the failure | 200, `Shipped` (redelivery) | 200, `Shipped` | Pass |

## Authorization and validation

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-FUL-09 | `GET /api/orders/{id}/timeline` anonymous / customer of another order / warehouse | 401 / 403 / 403 | 401 / 403 / 403 | Pass |
| P-FUL-10 | `POST /api/orders/{id}/ship` anonymous / customer | 401 / 403 | 401 / 403 | Pass |
| P-FUL-11 | `POST /api/orders/{id}/ship` as `warehouse@` | 200 (the keeper hands the parcel over) | 200, `PartiallyShipped` | Pass |
| P-FUL-12 | `GET /api/orders/sla` as customer | 403 | 403 | Pass |
| P-FUL-13 | Note with whitespace only | 400 `order.note_invalid` | 400 «متن یادداشت خالی است.» | Pass |
| P-FUL-14 | `delivery-failed` with an unknown reason | 400 | 400 | Pass |
| P-FUL-15 | `POST /api/orders/{id}/ship` with an empty line list | 400 `order.shipment_quantity_invalid` | 400 | Pass |

## SLA queue

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-FUL-16 | `GET /api/orders/sla` with nothing overdue | 200, `count: 0`, `slaHours: 48` | 200, `count:0`, `slaHours:48` | Pass |
| P-FUL-17 | Same call after backdating one `Processing` order by 72 h | 200, the order listed with `ageHours: 72` and its total | 200, `count:1`, `ageHours:72`, total 272,000 | Pass |
| P-FUL-18 | Cancel the rest of a partly shipped line | 200, status `Shipped` (everything is now shipped or cancelled), one restock | 200, `Shipped`, `canceledAmount` 68,000, `restockedLines:1` | Pass |

## Bugs found by running the API

1. `IsPartiallyShipped` was derived from the line quantities, so an order whose remainder was
   cancelled reported `partiallyShipped:true` while its status said `Shipped`. It now follows the
   status, so the flag and the status can never disagree.
2. `POST /api/orders/{id}/ship` was guarded by the `BackOffice` policy, which excludes the
   `Warehouse` role, so the person who actually hands the parcel to the courier got 403. The endpoint
   now uses the `Warehouse` policy. Cancelling goods stays `BackOffice` because it moves money.
3. The `StatusChangedAt` column was added with a year-1 default, which would have put the whole order
   history into the SLA queue. The migration backfills it from `CreatedAt` before the index is used.

## Notes

- The cancel-lines endpoint reports `canceledAmount`; the money leaves the shop through
  `POST /api/payments/refunds`, which is the only place that moves money (WP9).
- Restock is idempotent per cancellation event: the ledger reference is derived from the order id and
  the cumulative cancelled quantities, so a retried request writes nothing and a new cancellation
  writes its own row.
