# Data and platform — challenge scenarios

## Normal flow

1. Each module owns its DbContext and database; modules talk through contracts or integration events.
2. Integration events are written to an outbox in the same transaction as the state change and consumed idempotently.
3. Lists are paginated with a bounded page size; reports are precomputed.
4. Persian text is normalised before storage and search.

## Challenge scenarios

| Trigger | What can go wrong | Rule | API | Message | Compensation | Test | Status |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Event delivery between services fails | Lost side effect | Outbox + retry + dead-letter queue | `202` | Admin: «رویداد در صف تلاش مجدد است.» | Replay from the outbox | `T-DAT-001` | Open |
| Slow or failing downstream service | Whole storefront fails | Timeouts and graceful degradation; the catalog still renders when inventory is down | `200` with a degraded flag | «موجودی لحظه‌ای در دسترس نیست.» | Cached availability | `T-DAT-002` | Open |
| Unbounded query | Memory blow-up | Page size capped server-side; `totalCount` returned separately | `400` `pagination.page_size_too_large` | — | Clamp to the cap | `T-DAT-003` | Partial (orders paginated) |
| N+1 queries in a list | Slow list | Projection queries with explicit joins | — | — | — | `T-DAT-004` | Open |
| Heavy report request | Request timeout | Reports are precomputed or cached per period | `202` | «گزارش در حال آماده‌سازی است.» | Cached result | `T-DAT-005` | Open |
| Arabic yeh/kaf, ZWNJ, Persian digits in phone or search | Search misses results | Normalize Arabic yeh/kaf and ZWNJ for catalog search; normalize Persian and Arabic digits in address phone and postal code | `200` search; `201` address with canonical numbers | — | Product names stay readable; phone and postal code are stored as ASCII digits | `T-DAT-006` | Covered (`PersianSearchIntegrationTests.Arabic_keyboard_letters_and_zwnj_match_a_persian_catalog_name` and `AddressNumberNormalizationTests.Persian_digits_in_phone_and_postal_code_are_stored_as_ascii_digits`) |
| RTL in invoices and CSV | Garbled Persian | UTF-8 with BOM for CSV; RTL layout for PDF | `200` | — | — | `T-DAT-007` | Open |
| Slug change | Broken links and lost SEO | Old slug kept in history and answered with a 301 | `301` | — | Redirect table | `T-DAT-008` | Open |
| Deleted product page requested | 404 with no guidance | Return 410 with similar-product suggestions | `410` | «این کالا دیگر موجود نیست؛ کالاهای مشابه را ببینید.» | — | `T-DAT-009` | Open |
| Migration on a table with existing data | Failed deploy | Migrations are additive; backfills run separately and are idempotent | — | — | — | `T-DAT-010` | Open |
| Backup and restore | Data loss | Nightly full backup plus point-in-time recovery; restore runbook | — | — | — | `T-DAT-011` | Open |
| Concurrent edit of the same product | Lost update | Rowversion + `If-Match` (D-14) | `409` `product.concurrency_conflict` | «این کالا توسط کاربر دیگری تغییر کرد.» | Client reloads | `T-DAT-012` | Open |

## KPIs

| Metric | Computation | Screen |
| --- | --- | --- |
| p95 API latency | 95th percentile of request duration | dashboard (`screen: —`) |
| Error rate | 5xx ÷ total requests | dashboard (`screen: —`) |
| Outbox backlog | unconsumed outbox rows | dashboard (`screen: —`) |
| Cache hit ratio | hits ÷ (hits + misses) | dashboard (`screen: —`) |
