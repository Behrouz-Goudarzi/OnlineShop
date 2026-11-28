# Round 2 — final report (2026-11-28)

This round had five work packages requested: decisions, challenge scenarios, API slices 2–14,
a visible UI overhaul, security follow-up, and the quality gates. Four work packages are
committed and green. Slices 3, 4, 6–14 and the full UI rollout are **not** done. The sections
below separate what exists from what does not, so nothing here is claimed without a test.

## 1. What changed

### WP0 — Decision register (`84fe098`)

`docs/business/shared/decisions.md` resolves D-01 … D-20 with a default, a reason, a config key
and the modules each decision touches. A second table lists the decisions that were still not
wired to configuration, so later slices know what to add.

### WP1 — Challenge scenarios (`7e75f52`)

`docs/business/shared/challenges/` holds nine files: a README plus one file per area. Each file
has the normal flow, a challenge table (trigger, failure, rule, API response, message,
compensation, test ID, status) and per-module KPIs. 110 scenarios were written.

### WP2 — Foundation: error codes and audit trail (`8661405`)

- `Shared/Shared/Seedwork/Errors/ErrorCodes.cs` — about 40 stable dotted codes.
- `DomainException` carries the code and the HTTP status; `ApiExceptionHandler` puts `code`
  into ProblemDetails; `ValidationEndpointFilter` emits `request.invalid`.
- New module `Services/Audit/Audit` with `AuditEntry`, its own `DbContext`, `IAuditWriter`
  (never throws into the caller), `GET /api/admin/audit` under `AdminOnly`, and a migration.
- `AuditTrailMiddleware` records every successful back-office write.
- Back-office screen at `/audit`.

### WP3 — Pricing engine and cart quote (`b898f85`)

New pure-domain module `Services/Pricing/Pricing`:

- `PricingCalculator` is the only implementation of D-01…D-04 and D-11: whole-Rial half-up
  rounding, quantity-tier promotion, proportional order-discount allocation with the rounding
  remainder on the last line that has room, tax extracted from tax-inclusive prices,
  free-shipping threshold, per-order quantity cap, and a configurable line floor.
- `POST /api/cart/quote` takes product ids and quantities only and returns the full breakdown
  plus a `warnings` list for price changes.
- `OrderLine` now rounds with the same arithmetic, and `CreateOrderHandler` prices through the
  calculator, so the confirmed quote equals the stored order total.
- The storefront checkout summary is driven by the quote and shows price-change notices.
- `Pricing` configuration section: `RepriceOnCheckout`, `PricesIncludeTax`, `DefaultTaxRate`,
  `FreeShippingThreshold`, `MaxQuantityPerOrder`, `MinimumLineTotal`.

### WP4 — Single order state machine (`e732787`)

`OrderStatusMachine` owns the only transition table and throws
`DomainException(order.invalid_transition, 409)`. Every aggregate transition method delegates to
it. The legacy `Cancelled` (6) value normalizes to `Canceled` (9), so one status has one stored
value. The back-office status options mirror the table. The admin orders list total now uses the
same whole-Rial arithmetic as the order line.

## 2. Business logic that is now enforced

| Decision | Enforced where | Test |
| --- | --- | --- |
| D-01 whole Rial, half-up, remainder on the last line | `PricingCalculator`, `OrderLine`, `GetOrdersHandler` | `PricingCalculatorTests` |
| D-02 order of operations, no negative totals, line floor | `PricingCalculator` | `PricingCalculatorTests` |
| D-04 tax-inclusive prices with per-line breakdown | `PricingCalculator` | `PricingCalculatorTests` |
| D-11 re-price at checkout with a change notice | `POST /api/cart/quote` | `PricingCalculatorTests` |
| D-17 quantity limits | `PricingCalculator` | `PricingCalculatorTests` |
| D-19 access trail for back-office writes | `AuditTrailMiddleware` | `AuditEntryTests` |
| Order lifecycle guard | `OrderStatusMachine` | `OrderStatusMachineTests` |

## 3. UI and presentation

- Storefront checkout now renders a server breakdown: subtotal, discount, VAT line, shipping,
  final total, and a price-change notice (`.inline-notice` in `styles/components.css`).
- Back-office order status options are generated from the same transition table as the domain,
  and the status filter uses `Canceled`.
- The audit screen lists back-office activity with paging.

The full design-system rollout described in §4 of the prompt — replacing every legacy
per-feature style, adding DatePicker/Stepper/Drawer/Dropdown/Toast/ConfirmDialog/EmptyState/
DataTable bulk actions/Command palette, and the before/after screenshot set — is **not done**.
`docs/analysis/ui/` therefore does not exist yet.

## 4. Verification actually run

| Command | Result |
| --- | --- |
| `dotnet build OnlineShop.slnx -c Release` | 0 warnings, 0 errors |
| `dotnet test Tests/Domain.Tests -c Release` | 95/95 passed |
| `dotnet list OnlineShop.slnx package --vulnerable --include-transitive` | no vulnerable packages in any of the 17 projects |
| `npm run typecheck` (backoffice.react) | passed |
| `npm test` (backoffice.react) | 56/56 passed |
| `npm run build` (backoffice.react) | passed |
| `npm audit --audit-level=high` (backoffice.react) | 0 vulnerabilities |
| `npm run typecheck` / `npm run build` (WebApp.React) | passed |
| `npm audit --audit-level=high` (WebApp.React) | 0 vulnerabilities |

The back-office audit was clean only after upgrading `vitest` from 3.2.7 to 4.1.12: the old
version pulled `tinypool@1.1.1`, which carries two critical advisories. The upgrade is
dev-only and all 56 tests still pass.

## 5. Scenario coverage

`docs/business/shared/traceability/scenario-test-map.md` is the summary. Current state:

| Area | Scenarios | Covered | Partial | Open |
| --- | --- | --- | --- | --- |
| accounting | 8 | 2 | 0 | 6 |
| catalog-content-shipping | 15 | 4 | 3 | 8 |
| checkout-and-payment | 16 | 1 | 1 | 14 |
| data-and-platform | 12 | 0 | 1 | 11 |
| identity-and-security | 14 | 2 | 5 | 7 |
| inventory-and-cart | 10 | 1 | 1 | 8 |
| orders-and-fulfilment | 12 | 2 | 2 | 8 |
| pricing-and-promotions | 10 | 3 | 2 | 5 |
| returns-and-refunds | 13 | 0 | 2 | 11 |
| **Total** | **110** | **15** | **17** | **78** |

The prompt requires every scenario to have a passing test. 78 do not, so the §6 gate
“every challenge scenario has a test ID and a passing test” is **not met**.

## 6. What is still open

| Slice | State |
| --- | --- |
| 3 — sales invoice linked to accounting, invoice PDF | not started |
| 4 — returns/RMA | not started |
| 5 — partial shipment, partial cancel, notes, timeline | state machine done; the rest needs columns and a migration |
| 6 — payments: idempotent callbacks, verify job, auto-refund, wallet split | not started |
| 7 — address book and one-page checkout API | not started |
| 8 — inventory atomic decrement, reservation expiry job, stock ledger | partially exists from an earlier round; not reviewed this round |
| 9 — coupons, loyalty, wallet, gift cards, referral | not started; the order aggregate has no order-discount field yet |
| 10 — abandoned cart | not started |
| 11 — server-side reports and CSV export | not started |
| 12 — SKU/brand/SEO/slug history/reviews/Q&A/back-in-stock | not started |
| 13 — dynamic sitemap | the storefront prerender already emits a sitemap; the API-side dynamic sitemap is not built |
| 14 — privacy export, anonymization, PII masking | not started; no admin list currently exposes phone, national ID or address, so there is nothing to mask yet |

## 7. Risks

- Integration tests (endpoint, authorization, IDOR, mass assignment, parallel requests) do not
  exist. `Tests/Domain.Tests` is a pure domain suite. Every “API” claim above is code
  inspection plus a successful build, not a request against a running database.
- `POST /api/cart/quote` does not check stock, only catalog availability. Stock is still
  enforced at order creation by the inventory reservation.
- The order aggregate has no order-level discount field, so a coupon cannot yet be applied to a
  stored order; the pricing engine already supports `orderDiscount`.
- `Pricing:DefaultTaxRate` ships at 0.09 as a placeholder. The real rate must be set before
  production.
- `GET /api/payments/channels/active` still has no explicit policy; it inherits
  authenticated-only. Safe while there is no guest checkout.

## 8. Recommended next step

Slice 9 (coupons) unblocks the most business value: it needs an `OrderDiscount` column and a
migration, and the pricing engine already accepts an order-level discount. After that, slice 4
(returns) because food retail disputes are the most common support load.

---

**Round 3 cross-reference (2026-11-28).** Every item listed as not done above was implemented in
Round 3. The integration tests this report called missing now exist (118 tests against a real
database, `Tests/Integration.Tests`, commit `d5e42a0`) and they found four real races, all fixed. The
coupon slice and the returns slice both landed (`6a5acb3`, `5efbb85`). The tax rate is now
configurable per category (D-04). The current state, the honest coverage numbers and the remaining
gaps are in [`final-round3-2026-11-28.md`](final-round3-2026-11-28.md).
