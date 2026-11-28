# 2026-11-28 — WP15 test checkpoint (tests-then-deferred exception)

1. **date** — 2026-11-28
2. **request** — Close the WP15 (§10) slice by landing the unit tests that its probes promised: the product address and its history, the Persian text folding, the Tehran day window and the CSV writer.
3. **TASK_CLASS** — `test`
4. **why-not-§13** — §13 (integration and parallel tests) is the last build stage and stays there. WP15 already carried its own domain units because they test pure domain behaviour with no database or host, so they were written with the slice rather than deferred. This entry records that exception so the ledger stays honest.
5. **tech-delta** — `Tests/Domain.Tests/ProductSeoAndExportTests.cs` (21 facts) covering: slug derivation from the name; rename-retires-the-old-address; a rename to the same address adds no history; `SetMerchandising` trims/caps and nulls blanks; SEO title and description caps and canonical; Arabic→Persian yeh/kaf folding; Persian and Arabic digit folding; ZWNJ handling; `Slugify`; `ToPersianDigits`; `TehranClock` UTC day bounds and Jalali formatting; and `CsvWriter` formula-injection prefixing and RFC-4180 quoting.
6. **test IDs** — `T-SEO-101`, `T-SEO-103`, `T-SEO-104`, `T-SEO-1xx` (2 unnumbered) and `T-REP-1xx` (5 CSV/clock cases). The remaining `P-SEO-*`, `P-REP-*` and `P-PRV-*` probes stay pending for §13.
7. **verification** — `dotnet build OnlineShop.slnx -c Release` 0 warnings / 0 errors. `dotnet test Tests/Domain.Tests -c Release` **220/220 passed** (199 → 220 with the 21 new facts).
8. **files** — `Tests/Domain.Tests/ProductSeoAndExportTests.cs`.
9. **outcome** — `executed`
