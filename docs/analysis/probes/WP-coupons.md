# WP-coupons — manual HTTP probes

Round 3 §0.5: every endpoint touched by the coupon work package was exercised against a running
API before any test was written. Each probe below becomes a pending test ID for §13.

## Environment

```
ASPNETCORE_ENVIRONMENT=Development
ASPNETCORE_URLS=http://localhost:5199
Database__MigrateOnStartup=true
Seed__CreateDemoUsers=true
ConnectionStrings__<Module>=Server=(localdb)\MSSQLLocalDB;Database=OnlineShop_Probe;Trusted_Connection=True;TrustServerCertificate=True
```

Seeded demo accounts (`Aa@123456`): `admin@onlineshop.local` (Admin+BackOffice),
`backoffice@onlineshop.local` (BackOffice), `warehouse@onlineshop.local` (Warehouse),
`customer@onlineshop.local` (Customer). Storefront seed: 44 products, 18 categories.

Probe product: `8fd428d1-1e81-49a1-992d-ddbe8a2c61f8` («آجیل مخلوط شب یلدا», 780 Rial per gram,
minimum 100 g, step 100 g, 3% tier at 1000 g).

## 1. Anonymous request

```
GET /api/admin/coupons
-> 401
```

Pending test: `P-CPN-ANON-01`.

## 2. Wrong role

```
GET /api/admin/coupons                       (Customer token)   -> 403
GET /api/admin/coupons                       (Warehouse token)  -> 403
GET /api/admin/coupons/{id}/performance      (Customer token)   -> 403
GET /api/admin/coupons                       (Admin token)      -> 200 {"items":[],"page":1,"pageSize":20,"totalCount":0}
```

Pending tests: `P-CPN-ROLE-01`, `P-CPN-ROLE-02`.

## 3. Invalid input

```
POST /api/admin/coupons
{"code":"BAD150","kind":1,"value":150,"minimumSubtotal":0,"globalLimit":0,"perUserLimit":1,"isExclusive":false}
-> 400 {"title":"خطا در پردازش درخواست","detail":"درصد تخفیف باید بین ۱ تا ۱۰۰ باشد.","code":"coupon.invalid"}
```

Pending test: `P-CPN-VALID-01`.

## 4. Happy path — create, activate, apply to a cart

```
POST /api/admin/coupons
{"code":"PROBE10","kind":1,"value":10,"minimumSubtotal":0,"globalLimit":5,"perUserLimit":1,"isExclusive":false}
-> 201 {"id":"c1151cd2-...","code":"PROBE10","status":"Draft"}

POST /api/admin/coupons/{id}/status {"status":2}
-> 200 {"id":"c1151cd2-...","status":"Active"}

POST /api/cart/coupon
{"code":"PROBE10","items":[{"productId":"8fd428d1-...","quantity":1000}]}
-> 200
{"quote":{"lines":[{"unitPrice":780,"quantity":1000,"gross":780000,"discount":99060,"net":680940,
 "tax":56224,"taxRate":0.09}],"subtotal":780000,"discount":99060,"shipping":0,"tax":56224,
 "total":680940,"currency":"TOM","pricesIncludeTax":true,"warnings":[]},
 "coupon":{"code":"PROBE10","discount":75660,"couponId":"c1151cd2-..."}}
```

The 1000 g line earns the 3% quantity tier (23 400), and the 10% coupon is computed on the
post-promotion subtotal (756 600 → 75 660), exactly the D-02 order. `discount` in the quote is the
sum of both (99 060) and `total` never goes below zero.

Pending tests: `P-CPN-APPLY-01`, `P-CPN-STACK-01`.

## 5. Rejected code explains why

```
POST /api/cart/coupon {"code":"NOPE404", ...}
-> 422 {"title":"کد تخفیف اعمال نشد","detail":"این کد تخفیف وجود ندارد.","code":"coupon.invalid"}
```

Pending test: `P-CPN-REJECT-01`.

## 6. Quantity rules still win over the coupon

```
POST /api/cart/coupon {"code":"PROBE10","items":[{"productId":"8fd428d1-...","quantity":2}]}
-> 400 {"detail":"مقدار «آجیل مخلوط شب یلدا» با حداقل، گام یا سقف مجاز فروش سازگار نیست.",
        "code":"cart.quantity_invalid"}
```

Pending test: `P-CPN-QTY-01`.

## 7. Optimistic concurrency (D-14)

```
PUT /api/admin/coupons/{id}   If-Match: AAAAAAAAB9E=   (stale)
-> 409 {"detail":"این کد تخفیف توسط کاربر دیگری تغییر کرده است؛ صفحه را تازه کنید.",
        "code":"request.concurrency_conflict"}

PUT /api/admin/coupons/{id}   If-Match: AAAAAAAAB9M=   (current)
-> 200 {"id":"c1151cd2-...","etag":"AAAAAAAAB9Q="}
```

Pending test: `P-CPN-ETAG-01`.

## 8. Performance report

```
GET /api/admin/coupons/{id}/performance
-> 200 {"reserved":0,"consumed":0,"released":0,"discountGiven":0,"globalLimit":5,"perUserLimit":1,"usedCount":0}
```

After one order was placed with the code:

```
-> 200 {"reserved":1,"consumed":0,"released":0,"discountGiven":0,"globalLimit":5,"perUserLimit":1,"usedCount":0}
```

Usage is reserved at order creation and counted only when payment succeeds (D-10).

Pending test: `P-CPN-PERF-01`.

## 9. Order creation with a coupon

```
POST /api/orders  Idempotency-Key: <guid>
{"confirm":true,"lines":[{"productId":"8fd428d1-...","quantity":1000}],
 "shippingZoneId":"9a3e7733-...","shippingMethodId":"408aadaf-...","couponCode":"PROBE10"}
-> 201 {"id":"cad047e2-...","status":"PendingPayment","total":693110.00,"shippingFee":50000.00,"currency":"TOM"}
```

The coupon had been raised to 15% by probe 7: 756 600 × 0.85 = 643 110, plus 50 000 shipping =
693 110. The stored order total matches the arithmetic exactly.

Pending test: `P-CPN-ORDER-01`.

## 10. Per-user limit blocks a second order

```
POST /api/orders  (same customer, same code, new Idempotency-Key)
-> 422 {"title":"کد تخفیف اعمال نشد","detail":"سهمیهٔ شما برای این کد تخفیف تمام شده است.",
        "code":"coupon.usage_limit"}
```

Pending test: `P-CPN-LIMIT-01`.

## 11. Idempotent replay — bug found and fixed

First run, before the fix:

```
POST /api/orders  Idempotency-Key: K   -> 201 {"id":"aa0a9df7-...","total":420000.00,...}
POST /api/orders  Idempotency-Key: K   -> 201 {"id":"aa0a9df7-...","total":30000.00,...}
```

The replay returned the same order id with a total of `shipping − discount`. Cause: `Order.Total`
is a computed property over the line collection, so projecting it inside a `Select` made EF
evaluate it client-side on an order whose lines were never loaded.

Fix: one shared `SelectSummary()` projection (`OrderSummaryQuery.cs`) keeps the money arithmetic in
SQL and is used by the order list and both replay paths.

After the fix:

```
POST /api/orders  Idempotency-Key: K   -> 201 {"id":"2cb946c4-...","total":420000.00,...}
POST /api/orders  Idempotency-Key: K   -> 201 {"id":"2cb946c4-...","total":420000.000000,...}
GET  /api/orders?page=1&pageSize=3     -> the same order appears once with total 420000.000000
```

Pending tests: `P-IDEM-REPLAY-01` (same key, same body → identical body), `P-IDEM-CONFLICT-01`
(same key, different body → conflict; **not yet implemented**, see D-21).

## 12. Coupon removal is stateless

```
DELETE /api/cart/coupon -> 204
```

The client simply re-quotes without a code. Pending test: `P-CPN-CLEAR-01`.
