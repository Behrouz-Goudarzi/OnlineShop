# Reports and privacy — challenge scenarios

Summary: 8 scenarios — 3 Covered, 5 Partial, 0 Open.

## Normal flow

1. Back-office staff reads sales KPIs for a bounded date window and compares the prior period.
2. CSV exports use UTF-8 with a BOM and locale-appropriate digits.
3. Customer data is masked by default; an authorized administrator can reveal or export it.
4. An anonymized account keeps its order history while direct identifiers are removed.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- |
| Staff opens the sales dashboard | KPIs are empty, incorrect or have no comparison window | Derive the bounded report from order data and include the prior period | `200` with current and previous KPIs | None | `T-REP-101` | Covered (`DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window`) |
| A requested report window is too long or extends past today | A costly query or misleading future data | Clamp the date range and explain each clamp in report notes | `200` with a bounded window | None | `T-REP-102` | Partial (manual probe `P-REP-02`) |
| Staff downloads dashboard KPIs as CSV | Excel misreads Persian text or digits | Return UTF-8 with BOM, Persian headers and Persian digits | `200` `text/csv` | None | `T-REP-103` | Covered (`DashboardReportTests.Dashboard_returns_kpis_for_paid_orders_and_a_comparison_window`) |
| Staff opens or downloads top products | Unpaid orders appear as sales or product rows are wrong | Rank products from paid order lines for the selected window | `200` JSON or `text/csv` | None | `T-REP-104` | Partial (manual probes `P-REP-04`, `P-REP-05`) |
| A customer requests the sales dashboard | Private business totals are disclosed | Restrict report endpoints to back-office roles | `403` | None | `T-REP-105` | Covered (`AuthorizationMatrixTests.Every_endpoint_enforces_its_policy`) |
| Staff lists or reveals a customer's personal data | Personal data is exposed without authorization | Mask by default; require an administrator to reveal | `200` masked; admin-only reveal | Record the reveal in the audit trail | `T-REP-106` | Partial (manual probes `P-PRV-01`–`P-PRV-04`) |
| A customer exports their own data | Export omits data or includes another customer's records | Scope export to the signed-in customer and return JSON | `200` `application/json` | None | `T-REP-107` | Partial (manual probe `P-PRV-05`) |
| An administrator anonymizes a customer | Orders disappear or identifying data remains | Remove direct identifiers and deactivate the account without deleting order history | `200` | Preserve non-identifying business records | `T-REP-108` | Partial (manual probe `P-PRV-06`) |
