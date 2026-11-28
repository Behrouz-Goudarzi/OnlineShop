# Round 3 — final report (2026-11-28)

Round 3 asked for eleven implementation stages, a security follow-up, an integration and parallel
test stage, and a quality gate. Every stage has code, and every gate that can run on this machine
was run. This report separates what a **test** proves from what only a **build** or a **manual
probe** proves, because Round 2 was criticised for blurring that line.

| Stage | State | Proof |
| --- | --- | --- |
| §1 baseline | Done | build + both front-end builds, see §7 |
| §2 coupons and promotions | Done | 11 probes, `ParallelCouponTests`, `PricingQuoteTests` |
| §3 returns and RMA | Done | 24 probes, `ReturnRequestTests` |
| §4 inventory | Done | 33 probes, `ParallelInventoryTests`, `InventoryTests` |
| §5 payments and refunds | Done | 24 probes, `ParallelPaymentTests`, `PaymentRefundTests` |
| §6 fulfilment | Done | 18 probes, `FulfilmentTests` |
| §7 invoice, accounting, PDF | Done | 25 probes, `InvoiceAccountingTests`, `ParallelPaymentTests` |
| §8 address book and one-page checkout | Done | 36 probes, `ParallelSlotCapacityTests`, `IdorAndMassAssignmentTests` |
| §9 wallet, gift card, loyalty, referral, abandoned cart | Done | 47 probes, `ParallelWalletGiftCardTests` |
| §10 product extras, sitemap, reports, privacy | Done | 22 probes, `ProductSeoAndExportTests` |
| §11 UI overhaul | Partial | typecheck, 72 Vitest tests, production build; **no screenshots** |
| §12 security follow-up | Done | 29 probes, `AuthorizationMatrixTests`, `IdorAndMassAssignmentTests` |
| §13 integration and parallel tests | Done | 118/118 integration tests, parallel tests ×3 |
| §14 quality gates | Done with two documented gaps | see §7 and §8 |

## 1. Changes per stage, with commits

### §2 Coupons and promotions — `6a5acb3`

`Services/Promotions/Promotions` with `Coupon`, `CouponRedemption` and a conditional
`UPDATE … WHERE Used < Limit` for both the global and the per-user ceiling. One coupon per order
(D-03); usage counted on payment success and released on cancel or failure (D-10); the discount
clamped to the subtotal (D-02). `POST /api/cart/coupon`, `DELETE /api/cart/coupon`, admin CRUD with
`If-Match`, and `GET /admin/coupons/{id}/performance`. Back-office coupon list and editor, storefront
coupon field with a reason on failure. Fixed a wrong total on the idempotent order replay.

### §3 Returns and RMA — `5efbb85`

`Services/Returns/Returns` with a `ReturnRequest` state machine (requested → approved/rejected →
inspected → refunded), the D-06 seven-day window and the food/perishable exception with 24 h photo
evidence, D-07 proportional refund, restock through the inventory ledger instead of a direct write.
Back-office RMA queue with SLA age and a refund preview; storefront return desk. Fixed two real
bugs: a 500 on the returns list and decisions that were never persisted.

### §4 Inventory — `8399bbb`

Warehouse transfers (`Requested → InTransit → PartiallyReceived → Received`, plus `Cancelled`) with
per-line quantities, an inventory outbox with a batched back-in-stock dispatcher, low-stock alerts,
and a stock-take warning that lists the reservations a cut would break.

### §5 Payments and refunds — `facbe61`

`IPaymentGateway` with idempotent create/verify/refund, an append-only `GatewayCallback` audit that
stores the raw body without secrets, signature and amount checks, a verify job for missing callbacks,
automatic refund of a double payment (D-08), the D-09 cash-on-delivery ceiling and city rules, and a
refund endpoint guarded by `Idempotency-Key` that falls back to the wallet. Fixed three unmapped
read-only columns and two nullable query parameters that answered 409.

### §6 Fulfilment — `e6c8953`

Partial shipment and partial cancel with per-line quantities, an append-only timeline, order notes,
the `PartiallyShipped` and `DeliveryFailed` statuses, an SLA queue, and a back-office fulfilment
desk. Fixed a partial flag that disagreed with the status, a ship endpoint the warehouse keeper
could not call, and a year-1 SLA default.

### §7 Invoice, accounting, PDF — `7e28f9a`

Immutable sales invoices with gap-free Jalali numbering, tax-inclusive sale postings that balance,
numbered journals, fiscal periods that refuse to close while a payment is pending, a posting
reconciliation screen with idempotent retry, and a Persian RTL PDF. Fixed an untranslatable
reconciliation query, a double-counted tax that unbalanced every posting, and a callback that failed
a captured payment when accounting refused.

### §8 Address book, delivery slots, one-page checkout — `a390520`

Owner-scoped addresses with normalized phone and postal code, a conditional slot take and release,
`GET /checkout/options`, `POST /checkout/quote` and `POST /checkout/orders`, guest checkout, and a
rebuilt storefront checkout page.

### §9 Wallet, gift cards, loyalty, referral, abandoned carts — `734560d`

New `Services/Loyalty` module: append-only wallet transactions with a keyed debit/credit, gift cards
whose balance cannot go negative under concurrency, loyalty tiers and points earned on paid lines,
referral rewards on the first paid order with self-referral blocked, and capped abandoned-cart
reminders. Real wallet refunds replaced the Round 2 reference string.

### §10 Product extras, sitemap, reports, privacy — `f4d8413`, `47a62d4`

SKU, brand, SEO fields, slug history with a 301-style resolution and 410 plus suggestions for a
deleted product, a dynamic sitemap, server-side sales reports with formula-injection-safe CSV, coupon
performance, PII masking with an audited reveal, export and anonymization. 21 domain units in
`ProductSeoAndExportTests`.

### §11 UI overhaul — `07acf7d`

The missing design-system components (DatePicker with Jalali, Stepper, Drawer, Dropdown, Toast,
ConfirmDialog, EmptyState, DataTable with bulk actions, column choice and saved views, Ctrl+K command
palette), a rebuilt back-office shell with grouped collapsible navigation and a live action center, a
dashboard built from the real report API with click-through tiles, and a storefront recently-viewed
rail.

### §12 Security follow-up — `52c5162`

Headers and CSP verified against a real response, an explicit CORS allow-list, per-IP throttles on
checkout submit and the gift-card endpoints, hashed OTPs with attempt limits, refresh-token rotation
with reuse detection, audited read-only time-limited impersonation behind a signed-marker guard, and
magic-byte upload checks. 29 probes in `docs/analysis/probes/WP-security.md`.

### §13 Integration and parallel tests — `d5e42a0`

New `Tests/Integration.Tests` project: `WebApplicationFactory` hosting the real API against LocalDB,
a throw-away database and web root per run, and helpers for anonymous, customer, warehouse,
back-office and admin sessions. Twelve test classes, 118 tests.

The suite found and the slice fixed **four real races and one data leak**:

| Bug | Where | Fix |
| --- | --- | --- |
| Two checkouts for one product deadlocked (SQL 1205) | `InventoryReservationService` | transaction-scoped `sp_getapplock` per product, ascending id order, taken **before any read** |
| A delivery place was taken and never released when stock was refused | `CreateOrderHandler` | release on every refusal path and on any exception |
| Concurrent refunds could refund more than was paid | `RefundService` | per-order application lock inside a transaction; joins the caller's transaction when one is open |
| Ten simultaneous callbacks each consumed stock, issued an invoice and posted a sale | `ConfirmPaymentEndpoint` | settlement serialized per order, payment re-read under the lock, losers answer `alreadySettled` |
| A duplicate `POST /api/orders` could be answered `409 out of stock` instead of replaying | `CreateOrderHandler` | the `Idempotency-Key` is claimed by the order insert itself (D-50) |
| Upload probes wrote files into the repository's `wwwroot` | `TestApiFactory` | temporary web root per run |

## 2. Decisions

D-01 … D-49 were set in Rounds 2 and 3 and are unchanged. One decision was added in this round:

| ID | Topic | Default | Config key |
| --- | --- | --- | --- |
| D-50 | One `Idempotency-Key` is one intent | A SHA-256 fingerprint of the customer, lines, quantities, coupon, channel, shipping method/zone/slot/date and confirm flag is stored with the key. Same fingerprint → the original 201 and body. Different fingerprint → 409 `idempotency.key_reused`. The key is claimed by inserting the order row, so a duplicate waits on the unique index and replays the winner. A refused order rolls the claim back. | none (behaviour) |

## 3. Scenario → test map

`docs/business/shared/traceability/scenario-test-map.md` was regenerated from the challenge files
after the integration suite landed.

| Area | Scenarios | Covered | Partial | Open |
| --- | --- | --- | --- | --- |
| accounting | 8 | 6 | 2 | 0 |
| catalog-content-shipping | 15 | 5 | 2 | 8 |
| checkout-and-payment | 18 | 8 | 7 | 3 |
| data-and-platform | 12 | 0 | 1 | 11 |
| identity-and-security | 14 | 3 | 4 | 7 |
| inventory-and-cart | 10 | 8 | 0 | 2 |
| orders-and-fulfilment | 10 | 8 | 1 | 1 |
| pricing-and-promotions | 10 | 5 | 3 | 2 |
| returns-and-refunds | 11 | 6 | 2 | 3 |
| **Total** | **108** | **49** | **22** | **37** |

Sixteen rows moved from Partial/Open to Covered in this round, each naming the test that proves it.
The remaining Open rows are listed with a reason in the map; the business-critical ones are
`T-PAY-008` (late payment), `T-PAY-011` (gateway down), `T-PAY-012` (wallet plus gateway split),
`T-INV-003` (reservation expires during the redirect) and `T-ORD-006` (two admins, one order).

## 4. What a test proves, and what it does not

**Proven by an automated test (118 integration + 220 domain + 72 front-end):**

- Every endpoint enforces its policy for anonymous, customer, warehouse, back-office and admin.
- A customer cannot read or write another customer's order, address, wallet, points or return, and
  cannot choose an address owner or send a price.
- The quote and the stored order total come from the catalogue price, never from the body.
- The last unit is sold to exactly one buyer; stock never goes negative; a reservation cannot be
  double-spent.
- A coupon's global and per-user limits hold under concurrency; an expired coupon is refused at
  order time.
- Ten identical payment callbacks create one payment, one invoice and one journal entry, and consume
  the stock hold exactly once.
- Concurrent refunds never exceed the paid amount; a second payment is refunded to the wallet.
- A gift card cannot be spent twice or go negative; a wallet credit with one key lands once.
- A delivery slot is never overbooked.
- The same `Idempotency-Key` with the same body returns the original order and holds one unit; with a
  different body it is refused with `idempotency.key_reused`.
- The React role helpers match the API policies.

**Proven only by build or manual probe:**

- The UI overhaul looks different: typecheck, 72 Vitest component tests and a production build pass,
  but no before/after screenshots exist.
- The Persian RTL invoice PDF renders correctly: the service is unit-tested and the endpoint probed,
  but no test opens the PDF and checks the text.
- CSP, HSTS, `frame-ancestors`, `Referrer-Policy` and CORS: verified with real responses in
  `WP-security.md`, not asserted by a test.
- OTP lockout, refresh-token reuse detection and impersonation: probed, not asserted by a test.
- The dashboard numbers: the report handler is unit-tested and probed; the screen is not.

## 5. Screenshots

`docs/analysis/ui/` is **empty**. §11 asked for before/after captures of every key screen in light and
dark, desktop and mobile, RTL. The "before" set could no longer be captured honestly, because the UI
commits (`07acf7d` and earlier) are already in the tree; capturing them now would be an "after" set
labelled "before". This is an open gap, not a completed item.

To produce the set, with both apps on their dev servers:

```powershell
cd Presentations/backoffice.react; npm run dev -- --port 5174
cd Presentations/WebApp.React;    npm run dev -- --port 5173
npx playwright screenshot --viewport-size=1440,900 --color-scheme=light http://localhost:5174/orders docs/analysis/ui/backoffice-orders-light-desktop.png
npx playwright screenshot --viewport-size=1440,900 --color-scheme=dark  http://localhost:5174/orders docs/analysis/ui/backoffice-orders-dark-desktop.png
npx playwright screenshot --viewport-size=390,844  --color-scheme=light http://localhost:5173/       docs/analysis/ui/storefront-home-light-mobile.png
npx playwright screenshot --viewport-size=390,844  --color-scheme=dark  http://localhost:5173/       docs/analysis/ui/storefront-home-dark-mobile.png
```

## 6. Remaining risks

| Risk | Owner | Why it remains |
| --- | --- | --- |
| No before/after screenshots | UI | the "before" state is no longer reproducible from the current tree |
| `WebApp.React` has no test script; neither app has an ESLint config | front end | adding a runner and a lint config is a separate work package; `npm run typecheck` and the production build are the current gates |
| `T-UI-01`…`T-UI-06` are not automated | UI | they describe screen behaviour; the component tests cover the components, not the pages |
| Parallel tests run at 10–20 concurrent requests | platform | proves the locks hold at that width; a load test at production width is still open |
| `data-and-platform` has 11 Open scenarios | platform | outbox delivery, N+1 detection, backup/restore and slug history have no harness yet |
| Late payment, gateway down, wallet-plus-gateway split, reservation expiry during redirect, two admins on one order | orders/payments | documented as Open with a probe; each needs a decision on the desired behaviour before a test can assert it |
| The integration suite needs LocalDB (Windows only) | CI | a containerised SQL Server would make it portable |
| Loyalty and reports have no challenge table with `T-…` IDs | docs | their races are tested, but they are not counted in the map |
| One 546 kB back-office chunk | front end | a build warning, not an error; route-level code splitting would fix it |

## 7. Commands to rerun the gates

```powershell
# stop a running API first: it locks the output files
Get-Process Api -ErrorAction SilentlyContinue | Stop-Process -Force

dotnet build OnlineShop.slnx -c Release
dotnet test Tests/Domain.Tests -c Release
dotnet test Tests/Integration.Tests/Integration.Tests.csproj -c Release
dotnet list OnlineShop.slnx package --vulnerable --include-transitive

cd Presentations/backoffice.react
npm run typecheck; npm test; npm run build; npm audit --audit-level=high

cd ../WebApp.React
npm run typecheck; npm run build; npm audit --audit-level=high
```

## 8. Gate results

| Gate | Result |
| --- | --- |
| `dotnet build OnlineShop.slnx -c Release` | **0 warnings, 0 errors** |
| `dotnet test Tests/Domain.Tests -c Release` | **220/220 passed** |
| `dotnet test Tests/Integration.Tests -c Release` | **118/118 passed**, twice consecutively (47 s, 39 s) |
| parallel tests repeated | `ParallelPaymentTests` and `IdempotencyTests` each run three times in isolation, green |
| `dotnet list … --vulnerable --include-transitive` | 20 projects, **no vulnerable package** |
| `backoffice.react` typecheck / test / build | clean / **72/72** / clean (one chunk-size warning) |
| `backoffice.react` `npm audit --audit-level=high` | **0 vulnerabilities** |
| `WebApp.React` typecheck / build | clean / clean (prerender reports the API unavailable, expected) |
| `WebApp.React` `npm audit --audit-level=high` | **0 vulnerabilities** |
| front-end lint | **not configured** — no ESLint config in either app |
| screenshots | **missing** — see §5 |

## 9. Verdict

The API is ready for the next stage: every stage of Round 3 has code, the build is clean, and the
money and stock paths are proven under concurrency by tests that assert the database. The storefront
and the back office are ready for a UI review, with the caveat that no screenshots exist to compare
against. Production readiness needs four things first: the screenshot set, an ESLint and test setup
for the storefront, decisions on the five business-critical Open scenarios, and a load test at
production width.
