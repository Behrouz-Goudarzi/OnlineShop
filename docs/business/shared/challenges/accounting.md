# Accounting — challenge scenarios

## Normal flow

1. A paid order posts sales revenue, VAT payable, inventory cost and a receivable/cash line.
2. A refund posts a reversing entry.
3. A stock movement posts inventory value changes.
4. Daily closing locks the period; later corrections must be reversing entries in the next period.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Order/payment/inventory event processed twice | Double posting | Handlers are idempotent on the event id; a processed event is skipped | `200` | — | None | `T-ACC-001` | Covered (`ParallelPaymentTests.A_duplicate_callback_creates_one_payment_one_invoice_and_one_sale`: ten identical callbacks give one payment row, one invoice and one journal entry) |
| Events arrive out of order | Wrong balances | Posting is keyed by business date, not arrival order; missing prerequisites are parked | `202` | Admin: «سند در انتظار رویداد پیش‌نیاز است.» | Retry queue | `T-ACC-002` | Partial (the posting is keyed by the invoice, not by arrival order; no out-of-order test yet) |
| Posting fails after the order succeeded | Silent revenue loss | Outbox retries; failures land in a reconciliation queue with an admin screen | `200` (order) | Admin: «سند حسابداری این سفارش ثبت نشد.» | Retry + manual reconciliation | `T-ACC-003` | Covered (`P-INV-01`/`P-INV-07`/`P-INV-24`; the failure is recorded and retried from the reconciliation screen) |
| Tax rate changes for old orders | Retroactive restatement | The rate used at order time is stored on the order line | `200` | — | None | `T-ACC-004` | Covered (`FulfilmentTests.A_line_keeps_the_tax_rate_that_was_charged_when_the_order_was_placed`) |
| Daily closing while payments are pending | Period closed with unsettled money | Closing warns and blocks when pending payments exist for the day | `409` `accounting.pending_payments` | «پرداخت‌های در انتظار وجود دارد؛ بستن دوره ممکن نیست.» | None | `T-ACC-005` | Partial (`P-INV-16` blocks the close; no automated test yet) |
| Posting into a closed period | Immutable period broken | Rejected; a reversing entry in the open period is suggested | `409` `accounting.period_closed` | «این دوره بسته شده است.» | None | `T-ACC-006` | Covered (`InvoiceAccountingTests.A_closed_period_rejects_a_posting_inside_it`) |
| Journal entry with unequal debit and credit | Broken ledger | `JournalEntry.Post` requires sum(debit) = sum(credit) | `400` `accounting.unbalanced` | «جمع بدهکار و بستانکار برابر نیست.» | None | `T-ACC-007` | Covered (`JournalPanel.test.tsx` + domain test) |
| Editing a posted entry | Tampered history | Posted entries are immutable | `409` `accounting.entry_posted` | «سند ثبت‌شده قابل ویرایش نیست.» | None | `T-ACC-008` | Covered |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| Trial balance difference | sum(debit) − sum(credit) | accounting (`/accounting`) |
| Unposted orders | paid orders without a journal entry | accounting (`screen: —`) |
| VAT payable | sum of VAT lines per period | accounting (`screen: —`) |
| Reconciliation backlog | events in the retry queue | accounting (`screen: —`) |
