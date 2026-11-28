# WP7 — Returns / RMA: manual HTTP probes

Date: 2026-11-28 · API: `http://localhost:5199` (Development, LocalDB `OnlineShop_Probe`)
Demo users, password `Aa@123456`: `admin@onlineshop.local`, `backoffice@onlineshop.local`,
`warehouse@onlineshop.local`, `customer@onlineshop.local`.

Every probe below becomes a pending test ID for §13 of the round-3 prompt.

| ID | Request | Expected | Observed | Result |
|---|---|---|---|---|
| P-RMA-01 | `GET /api/orders/{id}` as the owner | 200 with lines, `deliveredAt`, `nonReturnable` | 200, one line, `deliveredAt` set | Pass |
| P-RMA-02 | `GET /api/orders/{id}` anonymous | 401 | 401 | Pass |
| P-RMA-03 | `GET /api/returns` anonymous | 401 | 401 | Pass |
| P-RMA-04 | `GET /api/returns` as customer, no returns | 200, empty page | 200 `totalCount: 0` | Pass |
| P-RMA-05 | `GET /api/admin/returns` with a customer token | 403 | 403 | Pass |
| P-RMA-06 | `GET /api/admin/returns` with a warehouse token | 403 | 403 | Pass |
| P-RMA-07 | `POST /api/returns` 200 of 500 units on a 390,000 line | 201, `refundableAmount` 156,000 | 201, 156,000 | Pass |
| P-RMA-08 | `POST /api/admin/returns/{id}/refund` before inspection | 409 `return.invalid_transition` | 409 | Pass |
| P-RMA-09 | `POST /api/admin/returns/{id}/approve` | 200 `Approved`, persisted | 200, next request also reads `Approved` | Pass |
| P-RMA-10 | `POST .../inspect` with an amount above the paid total | 409 `refund.exceeds_paid` | 409 | Pass |
| P-RMA-11 | `POST .../inspect` with 150,000 | 200 `Inspected`, `shippingRefund` 0 for a change of mind | 200, 150,000 / 0 | Pass |
| P-RMA-12 | `POST .../refund` without `Idempotency-Key` | 400 | 400 | Pass |
| P-RMA-13 | `POST .../refund` with a key | 200 `Refunded`, reference `wallet:<key>` | 200 | Pass |
| P-RMA-14 | Same refund key repeated | 200, same reference, no second restock | 200, same reference | Pass |
| P-RMA-15 | Refund repeated with a *different* key | 200, still no second restock | ledger rows 46 → 46 | Pass |
| P-RMA-16 | Inventory ledger after refund | one `ReturnRestock` row, reference `Return {id:N}` | +200 `ReturnRestock` | Pass |
| P-RMA-17 | Other customer reads the order (IDOR) | 404 | 404 | Pass |
| P-RMA-18 | Other customer creates a return on that order (IDOR) | 404 | 404 | Pass |
| P-RMA-19 | Other customer reads the return by id (IDOR) | 404 | 404 | Pass |
| P-RMA-20 | Return on an order that was never delivered | 409 `return.window_closed` | 409 | Pass |
| P-RMA-21 | Return with quantity 0 | 400 `return.line_invalid` | 400 | Pass |
| P-RMA-22 | Damaged return without a photo | 400 `return.evidence_required` | 400 | Pass |
| P-RMA-23 | Product flagged `nonReturnable`, change-of-mind return | 409 `return.not_returnable` | 409 | Pass |
| P-RMA-24 | Same product, damaged + photo | 201, accepted | 201, `refundableAmount` 780 | Pass |

## Bugs found by these probes (both fixed)

1. **`GET /api/returns` answered 500.** The minimal API treated `int page` / `int pageSize` as
   required query parameters, so a request without them threw
   `BadHttpRequestException: Required parameter "int page" was not provided`. Fixed by giving the
   parameters defaults.
2. **Decisions were never persisted.** The handlers read through `IReadDbContext.Query<T>()`,
   which is `AsNoTracking()`, so `SaveChangesAsync` had nothing to write: `approve` answered
   `Approved` but the next read still said `Requested`. Fixed by reading through
   `db.Set<ReturnRequest>()` (tracked) and including the lines, which the refund path needs for the
   restock.

## Pending test IDs for §13

`P-RMA-01` … `P-RMA-24` above, plus the domain-level IDs already covered by
`Tests/Domain.Tests/ReturnRequestTests.cs` (`S-RMA-01` … `S-RMA-09`).
