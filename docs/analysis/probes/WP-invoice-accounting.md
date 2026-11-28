# WP11 — Invoice, accounting postings and PDF probes (2026-11-28)

Environment: Development, `http://localhost:5199`, one LocalDB database (`OnlineShop_Probe`), demo users
with `Aa@123456`. Fixtures: product `e7ec8b1f-1495-47f4-8b06-7823423aa33c` (آلو بخارا, 340/g, 100 g
steps), zone `9a3e7733-…`, method `408aadaf-…`, online channel `5f6c0ff8-…`. Chart of accounts created
during the probes: `1100` حساب‌های دریافتنی (Asset), `4100` درآمد فروش (Revenue), `2200` مالیات
پرداختنی (Liability). `Accounting` options keep the defaults from `AccountingOptions`.

Order → payment → invoice flow used by the probes: `POST /api/orders` (with `Idempotency-Key`) →
`POST /api/payments/checkout` → `POST /api/payments/callback` with `status=success` and the signed
`token`/`sig` from the redirect URL.

## Invoices

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-05 | `GET /api/invoices` as admin | 200, newest first | 200, 6 rows | Pass |
| P-INV-11 | `GET /api/invoices/{id}/pdf` as the owner | 200 `application/pdf` | 200, 25,583 bytes, starts `%PDF-1.4` | Pass |
| P-INV-12 | Same PDF anonymous | 401 | 401 | Pass |
| P-INV-13 | `GET /api/invoices/{id}` for another customer's invoice | 404 | 404 | Pass |
| P-INV-14 | `GET /api/invoices/not-a-guid` | 404 | 404 | Pass |
| P-INV-15 | `GET /api/invoices/{id}` as the owner | 200 with lines and per-line tax | 200, subtotal 34,000, tax 2,807 (9%), total 84,000, 1 line | Pass |
| P-INV-25 | Two paid orders in a row | gap-free numbers | `1405-00002`, `1405-00003`, … `1405-00006` with no holes | Pass |

PDF content check (PyMuPDF): one A4 page, 14 text blocks, none outside the page, no overlapping
blocks, fonts `Vazirmatn-Regular` and `Vazirmatn-Bold` embedded, Persian digits (`۱۴۰۵/۰۹/۰۷`,
`۳۴,۰۰۰`, `۸۴,۰۰۰`), tax line `مالیات (۹٪) ۲,۸۰۷`, and the footer "این فاکتور به‌صورت خودکار صادر شده و
قابل ویرایش نیست".

## Postings and reconciliation

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-01 | `GET /api/accounting/postings` as back office | 200 with failures and mismatches | 200, 1 failure (`سرفصل‌های حسابداری پیدا نشد: 1100, 4100, 2200`) and 1 mismatch | Pass |
| P-INV-02 | Same, anonymous | 401 | 401 | Pass |
| P-INV-03 | Same, as warehouse keeper | 403 | 403 | Pass |
| P-INV-04 | Same, as customer | 403 | 403 | Pass |
| P-INV-07 | `POST /api/accounting/postings/{id}/retry` after creating the three accounts | 200 `resolved:true` | 200 `{"resolved":true,"alreadyResolved":false}` | Pass |
| P-INV-08 | Same retry again | 200 `alreadyResolved:true`, no second entry | 200 `{"resolved":true,"alreadyResolved":true}` | Pass |
| P-INV-09 | Reconciliation after the retry | 0 failures, 0 mismatches | `failures=0 mismatches=0` | Pass |
| P-INV-10 | Retry an unknown failure id | 404 | 404 | Pass |

The journal entry written by the retry: debit 102,000 to `1100`, credit 93,578 to `4100`, credit 8,422
to `2200`, number `1` for fiscal year 1405.

## Fiscal periods

| ID | Request | Expected | Observed | Result |
| --- | --- | --- | --- | --- |
| P-INV-06 | `GET /api/accounting/periods` | 200 | 200, 1405 open (2026-03-21 → 2027-03-20) | Pass |
| P-INV-16 | Close while a payment is still awaiting the gateway | 409 `accounting.period_closed` with the count | 409, `2 پرداخت هنوز در انتظار پاسخ درگاه است` | Pass |
| P-INV-17 | Close with nothing pending | 200, `isClosed:true` | 200 | Pass |
| P-INV-18 | Close twice | 409 `accounting.period_closed` | 409 `این دورهٔ مالی قبلاً بسته شده است.` | Pass |
| P-INV-19 | Reopen | 200, `isClosed:false` | 200 | Pass |
| P-INV-20 | Close as warehouse keeper | 403 | 403 | Pass |
| P-INV-21 | Create a period for a year that already exists | 409 | 409 | Pass |
| P-INV-22 | Create a period with year 20 | 400 | 400 | Pass |
| P-INV-23 | `POST /api/payments/verify-pending` on a transaction older than the verify window | settles it | `{"settled":1}` | Pass |
| P-INV-24 | Pay an order while its fiscal period is closed | 200 `paid`, no invoice, a timeline note | 200 `paid`, 0 invoices, note `صدور فاکتور ناموفق بود: دورهٔ مالی 1405 بسته است…` | Pass |

## Bugs found by running the API

1. `GET /api/accounting/postings` answered 409 because the mismatch query compared a strongly typed
   invoice id through a value converter, which neither a correlated subquery nor `Contains` translates.
   Both sides are now read as plain Guids and the difference is taken in memory over a capped scan.
2. The sale posting was unbalanced (`accounting.unbalanced`): it credited `subtotal - discount +
   shipping` **plus** the tax, but prices are tax-inclusive (D-04), so the tax was counted twice. The
   goods value is now `total - tax`.
3. A refused posting (missing accounts, closed period, unbalanced entry) threw out of the payment
   callback, so a payment that had already been captured answered 400. Posting failures are now
   recorded instead of thrown, and the order settler writes the reason on the order timeline.
4. Journal entries were posted without a number. A per-year `JournalSequence` now numbers them
   gap-free inside the same transaction.
5. `FontManager.RegisterFont` is obsolete in QuestPDF 2026.9 and produced two build warnings;
   switched to `RegisterFontFromStream`.

## Notes

- The `1405-00001` invoice's journal entry has no number: it was posted before the journal sequence
  existed, in the probe database only.
- Credit notes are modelled (`InvoiceKind.CreditNote`, `JournalEntry.Reverse`) but no endpoint issues
  one yet; a refund currently posts nothing to accounting. Tracked as an open item for §9/§13.
- `Accounting:ReceivableAccountCode`, `SalesAccountCode`, `TaxPayableAccountCode`, `RefundAccountCode`
  and `PdfPerMinute` are configuration, not code.
