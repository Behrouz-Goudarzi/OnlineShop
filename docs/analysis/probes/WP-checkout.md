# WP12 — Address book, delivery slots and one-page checkout probes (2026-11-28)

Environment: Development, `http://localhost:5199`, LocalDB `OnlineShop_Probe`, demo users with
`Aa@123456`. Fixtures: customer address `9bd90afa-fc38-44c9-aea5-f47d1314b75e`, zone `3e2be0cf-200a-4e4e-ad68-591aa177c2a9`
(THR3, Tehran), method `408aadaf-33cc-4e70-9846-11caf8875c2a`, online channel `5f6c0ff8-2551-4d43-9dc7-014f93fda45b`,
product آلو بخارا `e7ec8b1f-1495-47f4-8b06-7823423aa33c` (340/g, 100 g steps). Slots created during the probes:
`100f85d7-d25a-4117-8520-416ed53a037c` (بازه صبح, capacity 5) and `49ab8c0c-81b7-4f4b-b2ec-1db76b8ce377`
(بازه عصر, capacity 1).

## Address book

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-CHK-01 | `POST /api/addresses` with Persian digits (`۰۹۱۲۳۴۵۶۷۸۹`, `۱۲۳۴۵۶۷۸۹۰`) | 201, digits folded | 201, phone `09123456789`, postal `1234567890` | Pass |
| P-CHK-02 | `GET /api/addresses` as the owner | 200, default first | 200, one row, `isDefault: true` | Pass |
| P-CHK-03 | `POST /api/addresses` with a 9-digit postal code | 400 `shipping.address_invalid` | 400 `shipping.address_invalid` | Pass |
| P-CHK-04 | `GET /api/addresses` anonymous | 401 | 401 | Pass |
| P-CHK-19 | `GET /api/addresses` as a second customer | 200, only own rows | 200, 0 rows | Pass |
| P-CHK-24 | `GET /api/addresses` as the warehouse account | 403 | 403 (was 200 before D-35) | Pass |

## Delivery options and slots

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-CHK-05 | `GET /api/shipping/options?city=تهران&subtotal=100000` | zone THR3, one method, slots | 200, zone `3e2be0cf…`, method `408aadaf…` fee 50,000, `slots: []` before any slot existed | Pass |
| P-CHK-06 | Same for a city outside every zone | 422 `shipping.out_of_area` | 422 `shipping.out_of_area` | Pass |
| P-CHK-07 | `POST /api/admin/shipping/slots` capacity 5 | 201 | 201 `100f85d7…` | Pass |
| P-CHK-08 | `POST /api/admin/shipping/slots` capacity 1 | 201 | 201 `49ab8c0c…` | Pass |
| P-CHK-09 | `GET /api/shipping/options` after the slots | slots with `remaining` | 200, 14 slot-days, first `remaining: 5` | Pass |
| P-CHK-31 | `GET /api/shipping/options` anonymous | 200 (public) | 200 | Pass |

## Quote and order

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-CHK-10 | `POST /api/checkout/quote` with the address, method and slot | priced by the engine | 200, subtotal 170,000, shipping 50,000, total 220,000, city تهران | Pass |
| P-CHK-11 | `POST /api/checkout/orders` with `Idempotency-Key` | 201 | 201 `a554787d…`, `PendingPayment` | Pass |
| P-CHK-12 | Same call with the same key | the same order | 201, identical id | Pass |
| P-CHK-13 | `GET /api/shipping/options` after the order | one place taken | `remaining: 4` | Pass |
| P-CHK-14 | Two concurrent orders on the capacity-1 slot | one 201, one 409 | `[201, 409]`, loser `shipping.slot_full` | Pass |
| P-CHK-15 | `PUT /api/orders/{id}/status` `Cancelled` on the winner | 200 | 200 `Canceled` | Pass |
| P-CHK-16 | Slot after the cancel | place released | `remaining: 1` | Pass |
| P-CHK-17 | Place again after the release | 201 | 201 `4afdca0f…` | Pass |
| P-CHK-27 | Order with an unknown slot id | 400 | 400 | Pass |
| P-CHK-30 | Slot without a date | 400 | 400 | Pass |

## Guest checkout

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-CHK-32 | `POST /api/checkout/quote` anonymous with a city | 200 | 200 | Pass |
| P-CHK-33 | `POST /api/checkout/guest-orders` with Persian-digit phone and postal code | 201, ownerless order | 201 `c7030981…`, `PendingPayment` | Pass |
| P-CHK-34 | `POST /api/payments/checkout` anonymous for that guest order | 200 | 200 | Pass |
| P-CHK-35 | `POST /api/payments/checkout` anonymous for a customer's order | 404 | 404 | Pass |
| P-CHK-36 | Guest order with phone `123` | 400 `shipping.address_invalid` | 400 | Pass |
| P-CHK-37 | Guest order without `Idempotency-Key` | 400 | 400 | Pass |

## Authorization matrix

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-CHK-20 | `POST /api/checkout/quote` with another customer's address id | 404 | 404 | Pass |
| P-CHK-21 | `POST /api/checkout/orders` with another customer's address id | 404 | 404 | Pass |
| P-CHK-22 | `GET /api/addresses` anonymous | 401 | 401 | Pass |
| P-CHK-23 | `GET /api/checkout/options` as the warehouse account | 403 | 403 | Pass |
| P-CHK-25 | `POST /api/admin/shipping/slots` as a customer | 403 | 403 | Pass |
| P-CHK-26 | `GET /api/admin/shipping/slots` as a customer | 403 | 403 | Pass |
| P-CHK-28 | `POST /api/checkout/quote` with no items | 400 | 400 | Pass |
| P-CHK-29 | `POST /api/checkout/quote` with an unknown product | 400 `cart.product_unavailable` | 400 | Pass |

Every `P-CHK-*` above is a pending test ID for §13.
