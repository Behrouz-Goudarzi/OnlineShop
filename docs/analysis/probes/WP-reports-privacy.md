# WP15 — Round 3 §10 probes (catalogue SEO, sitemap, reports, privacy)

Run: 2026-11-28, API on `http://localhost:5199`, `ASPNETCORE_ENVIRONMENT=Development`, database
`OnlineShop_Probe`, demo users with `Aa@123456`. Commands ran with `python _rep.py`.

Rows record the original manual probes. The Pending test column names the automated test where one has since been added.

| ID | Check | Observed | Verdict | Pending test |
| --- | --- | --- | --- | --- |
| P-SEO-01 | A new product is accepted by the admin API and answers with its id | 201 | Pass | `T-SEO-101` |
| P-SEO-02 | The product's current slug resolves to it | 200 `status=ok` | Pass | `T-SEO-102` |
| P-SEO-03 | Renaming the slug retires the old one, and the old address still resolves | set 200, old slug 200 `status=moved` | Pass | `T-SEO-103` |
| P-SEO-04 | The SKU (normalized, upper-cased), the brand and the SEO fields are stored | `SKU-PROBE-*`, `برند آزمون`, `عنوان سئو` | Pass | `T-SEO-104` |
| P-SEO-05 | The same SKU on the same product is accepted (not a false conflict) | 200 | Pass | `T-SEO-105` |
| P-SEO-06 | An address that never existed answers 404 | 404 | Pass | `T-SEO-106` |
| P-SEO-07 | An address whose product is archived answers 410 | 410 `status=gone` | Pass | `T-SEO-107` |
| P-SEO-08 | The dynamic sitemap is XML, paginated and absolute | 200 `application/xml`, `X-Total-Count: 62`, 10 `<loc>` for `pageSize=5` | Pass | `T-SEO-108` |
| P-SEO-09 | A page past the end is an empty urlset, not an error | 200, 0 `<loc>` | Pass | `T-SEO-109` |
| P-REP-01 | The dashboard returns KPIs and a comparison window | 200, populated revenue and paid orders, previous window present | Pass | Automated: `DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window` |
| P-REP-02 | A window longer than the cap is clamped and explained | 200, two notes: end clamped to today, window capped at 366 days | Pass | `T-REP-102` |
| P-REP-03 | The KPI report downloads as UTF-8 CSV with a BOM and Persian digits | 200 `text/csv`, BOM present, `شاخص` header | Pass | Automated: `DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window` |
| P-REP-04 | Top products come from the paid order lines | 200, 4 rows | Pass | `T-REP-104` |
| P-REP-05 | Top products download as CSV | 200 `text/csv` | Pass | `T-REP-105` |
| P-REP-06 | A customer cannot read the sales KPIs | 403 | Pass | `T-REP-106` |
| P-REP-07 | Coupon performance downloads as CSV | 200 `text/csv`, `شاخص` header | Pass | `T-REP-107` |
| P-PRV-01 | The customer list masks the e-mail | `o***@probe.local` | Pass | `T-PRV-101` |
| P-PRV-02 | The masked detail view answers for an admin | 200 | Pass | `T-PRV-102` |
| P-PRV-03 | Reveal returns the real value | 200, the real e-mail | Pass | `T-PRV-103` |
| P-PRV-04 | A customer cannot reveal anyone | 403 | Pass | `T-PRV-104` |
| P-PRV-05 | The customer's data exports as JSON | 200 `application/json` | Pass | `T-PRV-105` |
| P-PRV-06 | Anonymize erases the identity without deleting the account row | 200, `isActive=false`, `d***@removed.invalid` | Pass | `T-PRV-106` |

## Not covered by a probe (marked Open)

| §10 item | Status | Why |
| --- | --- | --- |
| Reviews with moderation | Done (pre-existing) | `ProductComment` has `IsApproved`/`Moderate`; `GET /api/admin/comments` and `PUT /api/admin/comments/{id}` already moderate. |
| Q&A with moderation | Open | No question entity exists yet. |
| Funnel events (view / add to cart / checkout start / payment start / success / abandon) | Open | No analytics-event table exists; the dashboard reports the order funnel from order statuses instead. |
| Cohorts, stock-out loss, precomputed rollups | Open | Documented as the next reporting step; the dashboard aggregates a bounded window in memory. |
