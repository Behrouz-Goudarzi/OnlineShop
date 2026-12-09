# Challenge scenarios

Every module documents its normal flow and a table of the situations that break it.
A scenario is only "covered" when a test with the listed ID exists and passes.

## Columns

| Column | Meaning |
| --- | --- |
| Trigger | What happens |
| What can go wrong | The failure the scenario exposes |
| Rule | The business rule that decides the outcome |
| API | HTTP status and stable error code the endpoint returns |
| Message | The Persian text the customer or admin sees |
| Compensation | What the system does to leave data consistent |
| Test | Test ID, or `—` when no test exists yet |

## Test ID convention

`T-<AREA>-<NNN>` — `INV` inventory, `CRT` cart, `PRM` pricing, `CHK` checkout,
`PAY` payment, `ORD` orders, `RET` returns, `ACC` accounting, `IDN` identity,
`SEC` security, `DAT` data/platform, `CAT` catalog, `SHP` shipping, `CNT` content.

## Status legend

- **Covered** — a test with this ID exists and passes.
- **Partial** — part of the rule is enforced in code and tested.
- **Open** — the rule is documented but not implemented.

The status column is the honest record. A scenario marked **Open** is a backlog item,
not a claim.

## KPI convention

Each module lists its KPIs as: metric, how it is computed, and the screen that shows it.
A KPI whose screen does not exist yet is marked `screen: —`.

## Files

| Area | File |
| --- | --- |
| Inventory and cart | `inventory-and-cart.md` |
| Pricing and promotions | `pricing-and-promotions.md` |
| Checkout and payment | `checkout-and-payment.md` |
| Orders and fulfilment | `orders-and-fulfilment.md` |
| Returns and refunds | `returns-and-refunds.md` |
| Accounting | `accounting.md` |
| Identity and security | `identity-and-security.md` |
| Data and platform | `data-and-platform.md` |
| Catalog, content, shipping, engagement | `catalog-content-shipping.md` |
| Loyalty and wallets | `loyalty-and-wallets.md` |
| Reports and privacy | `reports-and-privacy.md` |
