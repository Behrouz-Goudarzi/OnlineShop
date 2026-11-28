# Scenario → test coverage map

Generated from `docs/business/shared/challenges/*.md` on 2026-11-28.
The status column in each challenge file is the source of truth; this page is the summary.

| Area | Scenarios | Covered | Partial | Open |
| --- | --- | --- | --- | --- |
| accounting | 8 | 4 | 3 | 1 |
| catalog-content-shipping | 15 | 4 | 3 | 8 |
| checkout-and-payment | 18 | 3 | 10 | 5 |
| data-and-platform | 12 | 0 | 1 | 11 |
| identity-and-security | 14 | 2 | 5 | 7 |
| inventory-and-cart | 10 | 3 | 1 | 6 |
| loyalty-and-wallets | 12 | 0 | 12 | 0 |
| orders-and-fulfilment | 12 | 6 | 4 | 2 |
| pricing-and-promotions | 10 | 3 | 5 | 2 |
| returns-and-refunds | 13 | 5 | 3 | 5 |
| reports-and-privacy | 8 | 0 | 0 | 8 |
| **Total** | **132** | **30** | **47** | **55** |

## What "Covered" means here

A scenario is **Covered** only when a test with the listed ID exists and passes. The covered scenarios come from the existing `Tests/Domain.Tests` suite and the back-office
Vitest suite:

- `T-ACC-007`, `T-ACC-008` — journal balance and immutability (`JournalPanel.test.tsx`, `AggregateInvariantTests`).
- `T-ACC-003`, `T-ACC-004`, `T-ACC-006` — posting failure recorded and retried, the tax rate kept on the order line, and a posting refused in a closed period (`InvoiceAccountingTests`, `FulfilmentTests`, probes `P-INV-01`/`P-INV-07`/`P-INV-24`).
- `T-CAT-004` — image upload policy (`ImageUploadPolicyTests`).
- `T-CAT-006` — story slide needs media (`StoriesPanel.test.tsx`).
- `T-SHP-003` — slot end after start (`SlotsPanel.test.tsx`).
- `T-SHP-004` — free-shipping threshold (`ShippingDomainTests`).
- `T-CRT-002` — cart quantity min/max/increment (`AggregateInvariantTests`).
- `T-CHK-003` — order creation policy (`CustomerOrBackOffice`).
- `T-PRM-001` — a price change is re-detected and warned at quote (`PricingCalculatorTests`).
- `T-PRM-003`, `T-PRM-004` — totals and lines clamp at zero and a discount never exceeds the amount (`PricingCalculatorTests`).
- `T-RET-001` — the refund is proportional to the returned quantity and rounds half-up (`ReturnRequestTests`).
- `T-RET-002` — the seven-day window and the never-delivered case (`ReturnRequestTests`).
- `T-RET-003` — a non-returnable item is rejected for a change of mind and accepted when defective (`ReturnRequestTests`).
- `T-RET-005` — a second `MarkRefunded` is refused by the state machine (`ReturnRequestTests`).
- `T-RET-006` — inspection cannot approve more than the lines were paid (`ReturnRequestTests`).
- `T-INV-002`, `T-INV-004` — a stock-take below the reserved quantity warns and lists the holds (`P-INV-28`).
- `T-INV-005` — a partly received or cancelled transfer never loses or duplicates stock (`InventoryTests`, `P-INV-08`…`P-INV-17`).
- `T-INV-006` — one waiting row per customer and product, notified in batches (`InventoryTests`, `P-INV-18`…`P-INV-26`).
- `T-PAY-004`, `T-PAY-007` — a repeated callback and a forged signature (`P-PAY-08`, `P-PAY-04`).
- `T-PAY-010` — a double payment is refunded to the wallet automatically (`P-PAY-09`, `P-PAY-11`).

The remaining **55 open** scenarios are the backlog. They are not claimed as done.

The `reports-and-privacy` area (8 scenarios) comes from Round 3 §10 and is **Open** with a documented
reason: the code and the manual probes exist (`docs/analysis/probes/WP-reports-privacy.md`,
`WP-security.md`), but §13 has not yet converted those probes into automated tests. Funnel-event and
cohort scenarios are Open because no analytics-event entity exists yet.

## Rule

No scenario may move from **Open** to **Covered** without a test that fails before the
change and passes after it. The ledger entry for that work package must name the scenario ID.
